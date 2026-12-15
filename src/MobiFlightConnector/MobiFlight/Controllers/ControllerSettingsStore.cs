using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MobiFlight.Controllers
{
    /// <summary>
    /// Keeps the settings of every controller ever seen, keyed by serial.
    /// Legacy name-based exclusions are migrated on the fly when a controller is first seen (issue #1694).
    /// </summary>
    public class ControllerSettingsStore
    {
        private readonly Lock _gate = new();
        private readonly Func<string> _read;
        private readonly Action<string> _write;
        private Dictionary<string, ControllerSettingsEntry> _entries;

        /// <summary>
        /// The store backed by the user settings. Detection runs on background threads,
        /// so it only updates the setting in memory; it is written to disk with the next settings save.
        /// </summary>
        public static ControllerSettingsStore Default { get; } = new(
            () => Properties.Settings.Default.ControllerSettings,
            json => Properties.Settings.Default.ControllerSettings = json);

        /// <param name="read">Returns the persisted JSON.</param>
        /// <param name="write">Stores the updated JSON.</param>
        public ControllerSettingsStore(Func<string> read, Action<string> write)
        {
            ArgumentNullException.ThrowIfNull(read);
            ArgumentNullException.ThrowIfNull(write);
            _read = read;
            _write = write;
        }

        /// <summary>
        /// Records a detected controller and returns whether it is enabled.
        /// A controller seen for the first time is disabled if its name is in the legacy exclusion list.
        /// </summary>
        public bool RegisterDetectedController(string serial, string name, ControllerType type, IEnumerable<string> legacyExcludedNames)
        {
            ArgumentException.ThrowIfNullOrEmpty(serial);

            lock (_gate)
            {
                var entries = GetEntries();

                if (entries.TryGetValue(serial, out var entry))
                {
                    var lastKnownInfoChanged = entry.Name != name || entry.Type != type;
                    if (lastKnownInfoChanged)
                    {
                        entry.Name = name;
                        entry.Type = type;
                        Write();
                    }
                    return entry.Enabled;
                }

                var isLegacyExcluded = legacyExcludedNames?.Contains(name) ?? false;
                if (isLegacyExcluded)
                {
                    Log.Instance.log($"Migrated exclusion of controller {name} to serial {serial}.", LogSeverity.Info);
                }

                entries[serial] = new ControllerSettingsEntry { Name = name, Type = type, Enabled = !isLegacyExcluded };
                Write();
                return !isLegacyExcluded;
            }
        }

        /// <summary>
        /// Enables or disables a known controller.
        /// </summary>
        /// <returns><see langword="false"/> if no controller with this serial has been seen.</returns>
        public bool SetEnabled(string serial, bool enabled)
        {
            lock (_gate)
            {
                if (string.IsNullOrEmpty(serial) || !GetEntries().TryGetValue(serial, out var entry)) return false;

                entry.Enabled = enabled;
                Write();
                return true;
            }
        }

        /// <summary>
        /// Returns a copy of all known controllers keyed by serial.
        /// </summary>
        public Dictionary<string, ControllerSettingsEntry> GetAll()
        {
            lock (_gate)
            {
                return GetEntries().ToDictionary(e => e.Key, e => e.Value with { });
            }
        }

        private Dictionary<string, ControllerSettingsEntry> GetEntries()
        {
            if (_entries is not null) return _entries;

            try
            {
                var json = _read();
                _entries = string.IsNullOrWhiteSpace(json)
                    ? null
                    : JsonConvert.DeserializeObject<Dictionary<string, ControllerSettingsEntry>>(json);
            }
            catch (JsonException ex)
            {
                Log.Instance.log($"Controller settings could not be read and are reset: {ex.Message}", LogSeverity.Error);
            }

            _entries ??= new();
            return _entries;
        }

        private void Write()
        {
            _write(JsonConvert.SerializeObject(_entries));
        }
    }
}
