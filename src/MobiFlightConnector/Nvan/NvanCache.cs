using NVAN.A320.Sdk.Client;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MobiFlight.Nvan
{
    /// <summary>
    /// Connection to NVAN A320 Professional Systems (ws://host:port/api/ws) through the NVAN SDK <see cref="SystemsClient"/>.
    /// </summary>
    public class NvanCache : NvanCacheInterface
    {
        public event EventHandler Closed;
        public event EventHandler Connected;
        public event EventHandler ConnectionLost;
        public event EventHandler<string> AircraftChanged;

        public const string DefaultHost = "localhost";
        public const int DefaultPort = SystemsClient.DefaultPort;

        private readonly Lock _gate = new();
        private readonly Lock _refreshGate = new();

        private SystemsClient _client;

        // The SDK raises its events on a background task; the connection events are raised on the
        // thread that called Connect (the UI thread for the auto connect timer) like the other sim caches.
        private SynchronizationContext _eventContext;
        private volatile bool _connected = false;

        // Subscriptions belong to the current client; the SDK sends them again after it reconnects on its own.
        // A null value marks a path Systems refused so that it is not tried again on every read.
        private readonly ConcurrentDictionary<string, DatarefSubscription> _subscriptions = new ConcurrentDictionary<string, DatarefSubscription>();

        // Numeric values written in the last moment, read back instead of the not yet echoed value
        private const long RecentWriteValidityMs = 1000;
        private readonly ConcurrentDictionary<string, (double Value, long TickCount)> _recentWrites = new ConcurrentDictionary<string, (double Value, long TickCount)>();

        private Dictionary<string, NvanDataRefDescription> _dataRefDescriptions = new Dictionary<string, NvanDataRefDescription>();

        // The in-flight refresh; concurrent callers share this task. Guarded by _refreshGate.
        private Task<bool> _refreshTask;

        public bool Connect()
        {
            try
            {
                var host = !string.IsNullOrWhiteSpace(Properties.Settings.Default.NvanHost)
                    ? Properties.Settings.Default.NvanHost.Trim()
                    : DefaultHost;

                var port = Properties.Settings.Default.NvanPort > 0
                    ? Properties.Settings.Default.NvanPort
                    : DefaultPort;

                _eventContext = SynchronizationContext.Current;

                // Retry attempts must not leave clients behind that keep reconnecting in the background.
                _connected = false;
                DisposeClient();

                var client = new SystemsClient(host, port);
                client.ConnectionStateChanged += Client_ConnectionStateChanged;

                lock (_gate)
                {
                    _client = client;
                }

                client.Start();
                Log.Instance.log($"Connecting to NVAN Systems at {client.Address}", LogSeverity.Debug);
                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to connect to NVAN: {ex.Message}", LogSeverity.Error);
                _connected = false;
                return false;
            }
        }

        private void Client_ConnectionStateChanged(object sender, ConnectionStateChangedEventArgs e)
        {
            // Events of a client replaced by a newer connection attempt are ignored.
            if (!ReferenceEquals(sender, CurrentClient()))
            {
                return;
            }

            if (e.State == ConnectionState.Connected)
            {
                var wasConnected = _connected;
                _connected = true;

                if (e.SystemsRestarted)
                {
                    // A different Systems process may serve a different catalog.
                    ClearDataRefDescriptions();
                }

                if (!wasConnected)
                {
                    Log.Instance.log($"Connected to NVAN Systems {e.Info?.Name} ({e.Info?.Product} {e.Info?.Version}, SIM ID {e.Info?.SimId})", LogSeverity.Debug);
                    RaiseEvent(Connected);
                }
                return;
            }

            if (e.State == ConnectionState.Disconnected && _connected)
            {
                _connected = false;
                if (e.Error != null)
                {
                    Log.Instance.log($"NVAN connection lost: {e.Error.Message}", LogSeverity.Debug);
                }

                ClearDataRefDescriptions();
                RaiseEvent(ConnectionLost);
            }
        }

        private void RaiseEvent(EventHandler handler)
        {
            if (handler == null) return;

            var context = _eventContext;
            if (context == null)
            {
                handler(this, EventArgs.Empty);
                return;
            }

            context.Post(_ =>
            {
                try
                {
                    handler(this, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    Log.Instance.log($"Error handling NVAN connection event: {ex.Message}", LogSeverity.Error);
                }
            }, null);
        }

        private SystemsClient CurrentClient()
        {
            lock (_gate)
            {
                return _client;
            }
        }

        private void DisposeClient()
        {
            SystemsClient oldClient;
            lock (_gate)
            {
                oldClient = _client;
                _client = null;
            }

            _subscriptions.Clear();
            _recentWrites.Clear();
            ResetRefreshState();

            if (oldClient == null)
            {
                return;
            }

            oldClient.ConnectionStateChanged -= Client_ConnectionStateChanged;

            // Closing waits up to a second for Systems: never block the caller (UI thread) on it.
            LogTaskFault(oldClient.DisposeAsync().AsTask(), "Error disposing previous NVAN connection", LogSeverity.Debug);
        }

        private void ResetRefreshState()
        {
            lock (_refreshGate)
            {
                _refreshTask = null;
            }
        }

        private void ClearDataRefDescriptions()
        {
            lock (_gate)
            {
                _dataRefDescriptions = new Dictionary<string, NvanDataRefDescription>();
            }
            ResetRefreshState();
        }

        private static void LogTaskFault(Task task, string errorMessage, LogSeverity severity = LogSeverity.Error)
        {
            task.ContinueWith(t =>
            {
                Log.Instance.log($"{errorMessage}: {t.Exception?.GetBaseException().Message}", severity);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        public void Clear()
        {
            ClearDataRefDescriptions();
        }

        public bool Disconnect()
        {
            var wasConnected = _connected;
            _connected = false;

            DisposeClient();
            ClearDataRefDescriptions();

            if (wasConnected)
            {
                Closed?.Invoke(this, EventArgs.Empty);
            }

            return true;
        }

        public bool IsConnected()
        {
            return _connected && CurrentClient() != null;
        }

        public object readDataref(string datarefPath)
        {
            return TryReadDataref(datarefPath, out var value) ? value : (double)0;
        }

        public bool TryReadDataref(string datarefPath, out object value)
        {
            value = null;
            var client = CurrentClient();
            if (!IsConnected() || client == null || string.IsNullOrWhiteSpace(datarefPath))
            {
                return false;
            }

            try
            {
                if (!_subscriptions.ContainsKey(datarefPath))
                {
                    SubscribeToDataRef(client, datarefPath);
                    return false;
                }

                // Encoders are click counters written as "$+1": Systems echoes a write after up to a
                // tick plus 30 ms, so clicks faster than that must build on the value written last.
                if (_recentWrites.TryGetValue(datarefPath, out var written) &&
                    Environment.TickCount64 - written.TickCount < RecentWriteValidityMs)
                {
                    value = written.Value;
                    return true;
                }

                if (!client.TryGetValue(datarefPath, out var received))
                {
                    // Wait for Systems to send the first value
                    return false;
                }

                if (received.IsText)
                {
                    value = received.Text;
                    return true;
                }

                // Floats travel as the double of a single (26.2 arrives as 26.200000762939453);
                // AsString formats them with single precision so displays show 26.2.
                value = double.Parse(received.AsString(), NumberStyles.Float, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error reading NVAN dataref {datarefPath}: {ex.Message}", LogSeverity.Error);
                return false;
            }
        }

        public void Prefetch(IEnumerable<string> datarefPaths)
        {
            var client = CurrentClient();
            if (!IsConnected() || client == null || datarefPaths == null)
            {
                return;
            }

            // Exact paths only: a pattern ending in '*' would subscribe a whole panel
            var newPaths = datarefPaths
                .Where(path => !string.IsNullOrWhiteSpace(path) && !path.Contains('*') && !_subscriptions.ContainsKey(path))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (newPaths.Length == 0)
            {
                return;
            }

            DatarefSubscription subscription;
            try
            {
                // One subscription for all of them: a single request to Systems
                subscription = client.Subscribe(newPaths);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Cannot prefetch {newPaths.Length} NVAN datarefs: {ex.Message}", LogSeverity.Error);
                return;
            }

            foreach (var path in newPaths)
            {
                _subscriptions.TryAdd(path, subscription);
            }

            Log.Instance.log($"Prefetching {newPaths.Length} NVAN datarefs used by input actions", LogSeverity.Debug);
        }

        private void SubscribeToDataRef(SystemsClient client, string datarefPath)
        {
            DatarefSubscription subscription = null;
            try
            {
                subscription = client.Subscribe([datarefPath]);
                Log.Instance.log($"Created subscription for NVAN dataref: {datarefPath}", LogSeverity.Debug);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Cannot subscribe to NVAN dataref '{datarefPath}': {ex.Message}", LogSeverity.Error);
            }

            if (!_subscriptions.TryAdd(datarefPath, subscription))
            {
                // Another thread subscribed meanwhile
                subscription?.Dispose();
            }
        }

        public void writeDataref(string datarefPath, object value)
        {
            var client = CurrentClient();
            if (!IsConnected() || client == null || string.IsNullOrWhiteSpace(datarefPath))
            {
                return;
            }

            try
            {
                NvanDataRefDescription description = null;
                lock (_gate)
                {
                    _dataRefDescriptions.TryGetValue(datarefPath, out description);
                }

                if (description != null && !description.CanWrite)
                {
                    Log.Instance.log($"NVAN dataref {datarefPath} is read only.", LogSeverity.Debug);
                    return;
                }

                var isStringDataRef = description?.DataType == "string";
                RememberWrite(datarefPath, value, isStringDataRef);
                LogTaskFault(SendWriteAsync(client, datarefPath, value, isStringDataRef), $"Failed to write NVAN dataref {datarefPath}");
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error writing NVAN dataref {datarefPath}: {ex.Message}", LogSeverity.Error);
            }
        }

        private void RememberWrite(string datarefPath, object value, bool isStringDataRef)
        {
            var number = isStringDataRef ? null : ToNumber(value);
            if (number is null)
            {
                _recentWrites.TryRemove(datarefPath, out _);
                return;
            }

            _recentWrites[datarefPath] = (number.Value, Environment.TickCount64);
        }

        private static double? ToNumber(object value)
        {
            switch (value)
            {
                case bool flag:
                    return flag ? 1 : 0;
                case string text:
                    return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
                case null:
                    return 0;
                case IConvertible:
                    try
                    {
                        return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                    }
                    catch (Exception)
                    {
                        return null;
                    }
                default:
                    return null;
            }
        }

        private static Task SendWriteAsync(SystemsClient client, string datarefPath, object value, bool isStringDataRef)
        {
            if (isStringDataRef)
            {
                return client.SetAsync(datarefPath, Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
            }

            switch (value)
            {
                case bool boolValue:
                    return client.SetAsync(datarefPath, boolValue);

                case string text:
                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                    {
                        return client.SetAsync(datarefPath, number);
                    }
                    if (bool.TryParse(text, out var flag))
                    {
                        return client.SetAsync(datarefPath, flag);
                    }
                    // Unknown type (catalog not loaded yet): Systems refuses text for numeric datarefs.
                    return client.SetAsync(datarefPath, text);

                case null:
                    return client.SetAsync(datarefPath, 0d);

                default:
                    return client.SetAsync(datarefPath, Convert.ToDouble(value, CultureInfo.InvariantCulture));
            }
        }

        public Task<bool> RefreshDataDefinitionsAsync()
        {
            lock (_refreshGate)
            {
                if (_refreshTask != null && !_refreshTask.IsCompleted)
                {
                    return _refreshTask;
                }

                var refreshTask = RefreshDataDefinitionsInternalAsync();
                _refreshTask = refreshTask;
                return refreshTask;
            }
        }

        private async Task<bool> RefreshDataDefinitionsInternalAsync()
        {
            var client = CurrentClient();
            if (!IsConnected() || client == null)
            {
                Log.Instance.log("Skipping NVAN data definitions refresh because the connection is not available.", LogSeverity.Warn);
                return false;
            }

            try
            {
                Log.Instance.log("Refreshing NVAN data definitions...", LogSeverity.Debug);

                var catalog = await client.GetCatalogAsync().ConfigureAwait(false);

                var descriptions = new Dictionary<string, NvanDataRefDescription>();
                foreach (var info in catalog.Where(info => !string.IsNullOrEmpty(info.Path)))
                {
                    descriptions[info.Path] = NvanDataRefDescription.FromDatarefInfo(info);
                }

                lock (_gate)
                {
                    // Discard the result if the connection was replaced during the refresh
                    if (!ReferenceEquals(client, _client))
                    {
                        Log.Instance.log("Discarding NVAN data definitions because the connection changed during refresh.", LogSeverity.Warn);
                        return false;
                    }

                    _dataRefDescriptions = descriptions;
                }

                Log.Instance.log($"Refreshed {descriptions.Count} NVAN data definitions", LogSeverity.Debug);
                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error refreshing NVAN data definitions: {ex.Message}", LogSeverity.Error);
                return false;
            }
        }

        public Dictionary<string, NvanDataRefDescription> GetDataRefDescriptions()
        {
            lock (_gate)
            {
                return new Dictionary<string, NvanDataRefDescription>(_dataRefDescriptions);
            }
        }
    }
}
