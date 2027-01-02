using HidSharp;
using MobiFlight.BrowserMessages;
using MobiFlight.Controllers;
using MobiFlight.Joysticks;
using MobiFlight.Joysticks.Cdu;
using Newtonsoft.Json;
using SharpDX.DirectInput;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using WebSocketSharp.Server;

namespace MobiFlight
{
    public class JoystickManager
    {
        // Set to true if any errors occurred when loading the definition files.
        // Used as part of the unit test automation to determine if the checked-in
        // JSON files are valid.
        public bool LoadingError = false;

        private static readonly SharpDX.DirectInput.DeviceType[] SupportedDeviceTypes =
        {
            SharpDX.DirectInput.DeviceType.Joystick,
            SharpDX.DirectInput.DeviceType.Gamepad,
            SharpDX.DirectInput.DeviceType.Driving,
            SharpDX.DirectInput.DeviceType.Flight,
            SharpDX.DirectInput.DeviceType.FirstPerson,
            SharpDX.DirectInput.DeviceType.Supplemental
        };

        public readonly List<JoystickDefinition> Definitions = new List<JoystickDefinition>();
        public event EventHandler Connected;
        public event ButtonEventHandler OnButtonPressed;
        private readonly Timer PollTimer = new Timer();

        /// <summary>Produces HOLD/REPEAT/LONG_RELEASE from joysticks' raw PRESS/RELEASE events.</summary>
        private readonly SyntheticButtonEventGenerator VirtualButtonEvents = new SyntheticButtonEventGenerator();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Joystick> Joysticks = new System.Collections.Concurrent.ConcurrentDictionary<string, Joystick>();
        private readonly List<Joystick> ExcludedJoysticks = new List<Joystick>();
        private IntPtr Handle;

        // Websocket Server on port 8320, not yet started
        WebSocketServer WSServer = new WebSocketServer(System.Net.IPAddress.Loopback, 8320);

        // Fans the CDU websocket paths this server hosts out to every device registered
        // on each one (e.g. a Winwing CDU and a MOZA MCDU sharing the same seat path).
        readonly ICduWebsocketHub CduHub;

        private readonly ControllerSettingsStore controllerSettings;

        public JoystickManager() : this(ControllerSettingsStore.Default)
        {
        }

        public JoystickManager(ControllerSettingsStore controllerSettings)
        {
            ArgumentNullException.ThrowIfNull(controllerSettings);
            this.controllerSettings = controllerSettings;

            CduHub = new CduWebsocketHub(WSServer);
            PollTimer.Interval = 20;
            PollTimer.Elapsed += PollTimer_Tick;
            MobiFlight.Joysticks.ControllerDefinitionMigrator.MigrateJoysticks();
            LoadDefinitions();

            VirtualButtonEvents.OnSyntheticEvent += (s, e) => OnButtonPressed?.Invoke(s, e);
        }

        /// <summary>
        /// Finds a JoystickDefinition by the device's instance name.
        /// </summary>
        /// <param name="instanceName">The instance name of the device.</param>
        /// <returns>The first definition matching the instanceMae, or null if none found.</returns>
        private JoystickDefinition GetDefinitionByInstanceName(String instanceName)
        {
            return Definitions.Find(definition => definition.InstanceName == instanceName);
        }

        /// <summary>
        /// Finds a JoystickDefinition by the device's vendor and product id.
        /// </summary>
        /// <param name="vendorId">The vendor id of the device.</param>
        /// <param name="productId">The product id of the device.</param>
        /// <returns>The first definition matching the product id, or null if none found.</returns>
        private JoystickDefinition GetDefinitionByProductId(int vendorId, int productId)
        {
            return Definitions.Find(def => (def.ProductId == productId && def.VendorId == vendorId));
        }

        /// <summary>
        /// Checks if a device is connected by <see cref="ConnectHidControllers"/> and must be skipped as a DirectInput controller.
        /// </summary>
        internal bool IsHandledAsHidController(int vendorId, int productId)
        {
            // Issue 3721: The DirectInput name can differ from the definition's name, so look up the definition by id.
            return HidControllerFactory.CanCreate(GetDefinitionByProductId(vendorId, productId)?.InstanceName);
        }

        /// <summary>
        /// Loads all joystick definitions from disk.
        /// </summary>
        public void LoadDefinitions()
        {
            var jsonFiles = Directory.GetFiles("Joysticks", "*.joystick.json", SearchOption.AllDirectories);
            var schemaFilePath = "Joysticks/mfjoystick.schema.json";

            var rawDefinitions = JsonBackedObject.LoadDefinitions<JoystickDefinition>(
                jsonFiles,
                schemaFilePath,
                onSuccess: (joystick, definitionFile) => Log.Instance.log($"Loaded joystick definition for {joystick.InstanceName}", LogSeverity.Debug),
                onError: () => LoadingError = true
            );

            // now we have a symmetry with the MidiBoardManager
            Definitions.Clear();
            Definitions.AddRange(rawDefinitions);

            MessageExchange.Instance.Publish(Definitions);
        }

        public string MapDeviceNameToLabel(string boardName, string deviceName)
        {
            var definition = Definitions.Find(def => def.InstanceName == boardName);
            return definition?.MapDeviceNameToLabel(deviceName) ?? deviceName;
        }

        public bool JoysticksConnected()
        {
            return Joysticks.Count > 0;
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                lock (Joysticks)
                {
                    foreach (Joystick js in Joysticks.Values)
                    {
                        try
                        {
                            js?.Update();
                        }
                        catch (Exception ex)
                        {
                            Log.Instance.log($"An exception occurred during joystick update for {js.Name}: {ex.Message}", LogSeverity.Error);
                        }
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // this exception is thrown when a joystick is disconnected and removed from the list of joysticks
            }
            catch (Exception ex)
            {
                // something else has happened
                Log.Instance.log($"An exception occurred during update {ex.Message}", LogSeverity.Error);
            }
        }

        public void Startup()
        {
            PollTimer.Start();
        }

        public void Shutdown()
        {
            PollTimer.Stop();
            VirtualButtonEvents.Stop();
            foreach (var js in Joysticks.Values)
            {
                js.Shutdown();
            }
            Joysticks.Clear();
            ExcludedJoysticks.Clear();
            if (WSServer.IsListening)
            {
                WSServer.Stop();
            }
        }

        public void Stop()
        {
            VirtualButtonEvents.Stop();
            foreach (var j in Joysticks.Values)
            {
                j.Stop();
            }
        }

        /// <summary>
        /// Returns the list of Joysticks sorted by name
        /// </summary>
        /// <returns>List of currently connected joysticks</returns>
        public virtual List<Joystick> GetJoysticks()
        {
            return Joysticks.Values.OrderBy(j => j.Name).ToList();
        }

        public List<Joystick> GetExcludedJoysticks()
        {
            return ExcludedJoysticks;
        }

        public void SetHandle(IntPtr handle)
        {
            Handle = handle;
        }

        public async void Connect()
        {
            Joysticks?.Clear();
            ExcludedJoysticks?.Clear();

            await ConnectDirectInputControllers().ConfigureAwait(false);
            ConnectHidControllers();

            if (JoysticksConnected())
            {
                Connected?.Invoke(this, null);
            }
        }

        private async Task ConnectDirectInputControllers()
        {
            try
            {
                var di = new SharpDX.DirectInput.DirectInput();

                List<string> settingsExcludedJoysticks = JsonConvert.DeserializeObject<List<string>>(Properties.Settings.Default.ExcludedJoysticks);

                // make this next call async so that it doesn't block the UI
                var devices = await Task.Run(() => di.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly).ToList())
                    .ConfigureAwait(false);

                devices.ForEach(d =>
                {
                    try
                    {
                        Log.Instance.log($"Found attached DirectInput controller: {d.InstanceName} Type: {d.Type} SubType: {d.Subtype}.", LogSeverity.Debug);

                        if (!SupportedDeviceTypes.Contains(d.Type))
                        {
                            Log.Instance.log($"Skipping unsupported controller: {d.InstanceName} Type: {d.Type} SubType: {d.Subtype}.", LogSeverity.Debug);
                            return;
                        }

                        var diJoystick = new SharpDX.DirectInput.Joystick(di, d.InstanceGuid);
                        var productId = diJoystick.Properties.ProductId;
                        var vendorId = diJoystick.Properties.VendorId;

                        // Check if this device should be handled later as an HID controller
                        if (IsHandledAsHidController(vendorId, productId))
                        {
                            return;
                        }

                        // Get the product name (handles special cases like VKB)
                        string productName = ControllerFactory.GetProductName(d, diJoystick, vendorId);

                        // Get the appropriate definition for this device
                        JoystickDefinition definition = GetJoystickDefinition(d.InstanceName, productName, vendorId, productId);

                        // Use factory to create appropriate controller instance
                        var js = ControllerFactory.Create(d, diJoystick, vendorId, productId, definition, CduHub);

                        // If factory returns null, create a standard Joystick
                        if (js == null)
                        {
                            js = new Joystick(diJoystick, definition);
                        }

                        if (!HasAxisOrButtons(js))
                        {
                            Log.Instance.log($"Skipping controller with no buttons or axis: {d.InstanceName}.", LogSeverity.Debug);
                            return;
                        }

                        // Check against exclusion list
                        if (TryExcludeJoystick(js, settingsExcludedJoysticks))
                        {
                            return;
                        }

                        if (Joysticks.ContainsKey(js.Serial))
                        {
                            Log.Instance.log(
                                $"Error adding DirectInput controller: {d.InstanceName} / {js.Serial}. Likely Joystick Serial conflict.",
                                LogSeverity.Error
                            );
                            return;
                        }

                        Log.Instance.log($"Adding attached controller: {d.InstanceName}", LogSeverity.Info);
                        Log.Instance.log($"Controller info: {d.InstanceName} / {js.Serial} (VID: {vendorId:X4} PID: {productId:X4}) - #Buttons: {js.Capabilities.ButtonCount} #Axis: {js.Capabilities.AxeCount}", LogSeverity.Debug);

                        js.Connect(Handle);
                        js.OnButtonPressed += Js_OnButtonPressed;
                        js.OnDisconnected += Js_OnDisconnected;

                        Joysticks[js.Serial] = js;
                    }
                    catch (Exception ex)
                    {
                        Log.Instance.log($"Error connecting DirectInput controller {d.InstanceName}: {ex.Message}", LogSeverity.Error);
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error enumerating DirectInput controllers: {ex.Message}", LogSeverity.Error);
            }
        }

        /// <summary>
        /// Gets the appropriate JoystickDefinition for a device.
        /// </summary>
        private JoystickDefinition GetJoystickDefinition(string instanceName, string productName, int vendorId, int productId)
        {
            // Octavi/IFR1 devices: statically set to Octavi
            if (instanceName == "Octavi" || instanceName == "IFR1")
            {
                return GetDefinitionByInstanceName("Octavi");
            }

            // Try to get definition by product name first, then by product ID
            return GetDefinitionByInstanceName(productName) ?? GetDefinitionByProductId(vendorId, productId);
        }
        /// <summary>Adds the joystick to the exclusion list if the user disabled it. Returns true when excluded.</summary>
        /// <param name="legacyExcludedJoysticks">Name-based exclusions of older versions, migrated on first sight.</param>
        internal bool TryExcludeJoystick(Joystick joystick, List<string> legacyExcludedJoysticks)
        {
            var isEnabled = controllerSettings.RegisterDetectedController(joystick.Serial, joystick.Name, Controllers.ControllerType.Joystick, legacyExcludedJoysticks);
            if (isEnabled) return false;

            Log.Instance.log($"Ignore attached joystick controller: {joystick.Name}.", LogSeverity.Info);
            ExcludedJoysticks.Add(joystick);
            return true;
        }

        private void ConnectHidControllers()
        {
            try
            {
                var allHidDevices = DeviceList.Local.GetHidDevices().ToList();
                Log.Instance.log($"Found {allHidDevices.Count} HID controllers", LogSeverity.Debug);
                List<string> settingsExcludedJoysticks = JsonConvert.DeserializeObject<List<string>>(Properties.Settings.Default.ExcludedJoysticks);

                allHidDevices.ForEach(hidDevice =>
                {
                    try
                    {
                        var vendorId = hidDevice.VendorID;
                        var productId = hidDevice.ProductID;

                        // Get the appropriate definition for this device, and skip if none found
                        var definition = GetDefinitionByProductId(vendorId, productId);
                        if (definition == null) return;

                        string serial;
                        try
                        {
                            serial = hidDevice.GetSerialNumber();
                        }
                        catch (Exception ex)
                        {
                            Log.Instance.log($"No serial number found. Using static fallback serial for HID controller {hidDevice.GetFriendlyName()}: {ex.Message}", LogSeverity.Info);
                            serial = null;
                        }

                        var joystick = HidControllerFactory.Create(serial, definition, CduHub);
                        if (joystick == null) return;

                        if (TryExcludeJoystick(joystick, settingsExcludedJoysticks))
                        {
                            return;
                        }

                        if (Joysticks.ContainsKey(joystick.Serial))
                        {
                            Log.Instance.log(
                                $"Error adding HID controller: {definition.InstanceName} / {joystick.Serial}. A Joystick Serial conflict.",
                                LogSeverity.Error
                            );
                            return;
                        }

                        Log.Instance.log($"Adding attached HID controller: {definition.InstanceName}", LogSeverity.Info);
                        Log.Instance.log($"Controller info: {definition.InstanceName} / {joystick.Serial} (VID: {vendorId:X4} PID: {productId:X4})", LogSeverity.Debug);

                        joystick.Connect(new IntPtr());
                        joystick.OnButtonPressed += Js_OnButtonPressed;
                        joystick.OnDisconnected += Js_OnDisconnected;

                        Joysticks[joystick.Serial] = joystick;
                    }
                    catch (Exception ex)
                    {
                        Log.Instance.log($"Error connecting HID controller {hidDevice.GetFriendlyName()}: {ex.Message}", LogSeverity.Error);
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error enumerating HID controllers: {ex.Message}", LogSeverity.Error);
            }
        }

        private void Js_OnDisconnected(object sender, EventArgs e)
        {
            var js = sender as Joystick;
            Log.Instance.log($"Joystick disconnected: {js.Name}.", LogSeverity.Info);
            Joysticks.TryRemove(js.Serial, out _);
        }

        private bool HasAxisOrButtons(Joystick js)
        {
            return
                js.Capabilities.AxeCount > 0 ||
                js.Capabilities.ButtonCount > 0;
        }

        private void Js_OnButtonPressed(object sender, InputEventArgs e)
        {
            foreach (var classified in VirtualButtonEvents.Observe(e))
            {
                OnButtonPressed?.Invoke(sender, classified);
            }
        }

        /// <summary>See SyntheticButtonEventGenerator.ResolveTimings.</summary>
        public void SetButtonTimingsResolver(Func<InputEventArgs, List<ButtonTimings>> resolver)
        {
            VirtualButtonEvents.ResolveTimings = resolver;
        }

        public virtual Joystick GetJoystickBySerial(string serial)
        {
            return Joysticks.Values.ToList().Find(js => js.Serial == serial);
        }

        public Dictionary<String, int> GetStatistics()
        {
            var result = new Dictionary<string, int>
            {
                ["Joysticks.Count"] = Joysticks.Count()
            };

            foreach (var joystick in Joysticks.Values)
            {
                var key = $"Joysticks.Model.{joystick.Name}";

                if (!result.ContainsKey(key))
                {
                    result[key] = 0;
                }

                result[key] += 1;
            }

            return result;
        }
    }
}