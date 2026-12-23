using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Outgoing;
using MobiFlight.Execution;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.Monitors;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Outgoing;
using MobiFlight.ProSim;
using MobiFlight.Scripts;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.ObjectModel;
using MobiFlight.Controllers;

namespace MobiFlight
{
    public interface IExecutionManager
    {
        Dictionary<String, MobiFlightVariable> GetAvailableVariables();
        ArcazeCache getModuleCache();
        JoystickManager GetJoystickManager();
        MobiFlightCache getMobiFlightModuleCache();
        ProSim.ProSimCacheInterface GetProSimCache();
        MidiBoardManager GetMidiBoardManager();
        // Add other methods and properties as needed
    }
    public class ExecutionManager : IExecutionManager
    {
        public event EventHandler OnConfigHasChanged;
        public event EventHandler OnExecute;
        public event EventHandler OnStarted;
        public event EventHandler OnStopped;
        public event EventHandler OnTestModeStarted;
        public event EventHandler OnTestModeStopped;
        public event EventHandler OnTestModeException;

        public event EventHandler OnSimAvailable;
        public event EventHandler OnSimUnavailable;
        public event EventHandler OnSimCacheClosed;
        public event EventHandler OnSimCacheConnected;
        public event EventHandler OnSimCacheConnectionLost;
        public event EventHandler<string> OnSimAircraftChanged;
        public event EventHandler<string> OnSimAircraftPathChanged;

        public event EventHandler OnModuleConnected;
        public event EventHandler OnModuleRemoved;
        public event EventHandler OnModuleCacheAvailable;
        public event EventHandler OnShutdown;
        public event EventHandler OnInitialModuleLookupFinished;
        public event EventHandler OnJoystickConnectedFinished;
        public event EventHandler OnMidiBoardConnectedFinished;

        public event EventHandler<Project> OnProjectChanged;


        public event EventHandler OnConfigListActionRecorded;
        public event EventHandler OnConfigListActionUndone;
        private readonly ConfigListUndoManager _configListUndoManager;

        public void RecordProfileAdded(ConfigFile file, int index)
        {
            _configListUndoManager.RecordProfileAdded(file, index);
        }

        public void RecordProfileMerged(List<ConfigFile> mergedFiles)
        {
            _configListUndoManager.RecordProfileMerged(mergedFiles);
        }

        public void CancelLastProfileMerge()
        {
            _configListUndoManager.CancelLastProfileMerge();
        }

        public void ClearConfigListUndoHistory()
        {
            _configListUndoManager.ClearConfigListUndoHistory();
        }

        public event EventHandler OnConfigListCreationApplied;

        /// <summary>
        /// a semaphore to prevent multiple execution of timer callback
        /// </summary>
        protected bool isExecuting = false;

        /// <summary>
        /// the timer used for polling
        /// </summary>
        private readonly EventTimer timer = new EventTimer();

        /// <summary>
        /// the timer used for auto connect of FSUIPC and Arcaze
        /// </summary>
        private readonly Timer autoConnectTimer = new Timer();

        /// <summary>
        /// the timer used for execution of test mode
        /// </summary>
        private readonly Timer testModeTimer = new Timer();

        private readonly Timer frontendUpdateTimer = new Timer();

        // test run started from the config wizard, evaluated on every tick
        private readonly Timer wizardTestTimer = new Timer();
        private OutputConfigItem wizardTestConfig;

        /// <summary>
        /// This list contains preparsed information and cached values for the supervised FSUIPC offsets
        /// </summary>
        readonly FSUIPCCacheInterface fsuipcCache;

        readonly SimConnectCacheInterface simConnectCache;
        readonly ProSim.ProSimCacheInterface proSimCache;

        readonly XplaneCacheInterface xplaneCache;

#if ARCAZE
        readonly ArcazeCache arcazeCache = new ArcazeCache();
#endif

#if MOBIFLIGHT
        readonly MobiFlightCache mobiFlightCache = new MobiFlightCache();
#endif
        readonly JoystickManager joystickManager = new JoystickManager();
        readonly MidiBoardManager midiBoardManager = new MidiBoardManager();

        /// <summary>
        /// Source of controllers seen before; replaceable in unit tests.
        /// </summary>
        internal ControllerSettingsStore ControllerSettings { get; set; } = ControllerSettingsStore.Default;

        /// <summary>
        /// The firmware jobs that run or failed, shown in the controller list (issue #1694); replaceable in unit tests.
        /// </summary>
        internal FirmwareJobRunner FirmwareJobs { get; set; }
        private readonly ConcurrentDictionary<ConfigFile, InputEventExecutor> _inputEventExecutors = new ConcurrentDictionary<ConfigFile, InputEventExecutor>();
        readonly InputActionExecutionCache inputActionExecutionCache = new InputActionExecutionCache();
        private ScriptRunner scriptRunner = null;
        readonly Dictionary<string, double> ScanForInputThreshold = new Dictionary<string, double>();

        /// <summary>The controller whose input events go to the frontend, set by the controller details.</summary>
        private volatile string watchedControllerSerial = null;

        public List<IConfigItem> ConfigItems
        {
            get
            {
                return _project.ConfigFiles.Count > ActiveConfigIndex
                    ? _project.ConfigFiles[ActiveConfigIndex].ConfigItems
                    : new List<IConfigItem>();
            }
        }

        private Project _project = new Project();

        private void Project_ProjectChanged(object sender, EventArgs e)
        {
            OnProjectChanged?.Invoke(this, Project);
        }

        public Project Project
        {
            get { return _project; }

            set
            {
                if (ReferenceEquals(_project, value))
                    return;

                ClearConfigListUndoHistory();

                // Unsubscribe from the previous project.
                _project.ProjectChanged -= Project_ProjectChanged;

                _project = value;

                // Subscribe to the new project.
                _project.ProjectChanged += Project_ProjectChanged;

                OnProjectChanged?.Invoke(this, Project);
            }
        }

        public int ActiveConfigIndex { get; internal set; } = 0;

        private bool _autoConnectTimerRunning = false;

        FlightSimType LastDetectedSim = FlightSimType.NONE;

        // ProSim connection retry tracking
        private int _proSimConnectionAttempts = 0;
        private bool _proSimConnectionDisabled = false;

        OutputConfigItem ConfigItemInTestMode = null;
        ConcurrentDictionary<string, IConfigItem> updatedValues = new ConcurrentDictionary<string, IConfigItem>();
        bool updateFrontend = true;

        public ExecutionManager(IntPtr handle)
            : this(handle, new XplaneCache(), new SimConnectCache(), new Fsuipc2Cache(), new ProSimCache())
        {
        }

        public ExecutionManager(
            IntPtr handle,
            XplaneCacheInterface xplaneCache,
            SimConnectCacheInterface simConnectCache,
            FSUIPCCacheInterface fsuipcCache,
            ProSimCacheInterface proSimCache)
        {
            // Register the initial project's change notifications.
            _project.ProjectChanged += Project_ProjectChanged;

            _configListUndoManager = new ConfigListUndoManager(this);
            FirmwareJobs = new FirmwareJobRunner(PublishConnectedDevices, OnFirmwareJobsRunningChanged);

            this.xplaneCache = xplaneCache;
            this.simConnectCache = simConnectCache;
            this.fsuipcCache = fsuipcCache;
            this.proSimCache = proSimCache;

            this.fsuipcCache.ConnectionLost += new EventHandler(FsuipcCache_ConnectionLost);
            this.fsuipcCache.Connected += new EventHandler(FsuipcCache_Connected);
            this.fsuipcCache.Closed += new EventHandler(FsuipcCache_Closed);
            this.fsuipcCache.AircraftChanged += new EventHandler<string>(sim_AircraftChanged);

            this.simConnectCache.SetHandle(handle);
            this.simConnectCache.ConnectionLost += new EventHandler(simConnect_ConnectionLost);
            this.simConnectCache.Connected += new EventHandler(simConnect_Connected);
            this.simConnectCache.Closed += new EventHandler(simConnect_Closed);
            this.simConnectCache.AircraftChanged += new EventHandler<string>(sim_AircraftChanged);
            this.simConnectCache.AircraftPathChanged += new EventHandler<string>(simConnect_AircraftPathChanged);

            this.xplaneCache.ConnectionLost += new EventHandler(simConnect_ConnectionLost);
            this.xplaneCache.Connected += new EventHandler(simConnect_Connected);
            this.xplaneCache.Closed += new EventHandler(simConnect_Closed);
            this.xplaneCache.AircraftChanged += new EventHandler<string>(sim_AircraftChanged);

            this.proSimCache.ConnectionLost += new EventHandler(proSim_ConnectionLost);
            this.proSimCache.Connected += new EventHandler(proSim_Connected);
            this.proSimCache.Closed += new EventHandler(proSim_Closed);
            this.proSimCache.AircraftChanged += new EventHandler<string>(sim_AircraftChanged);

#if ARCAZE
            arcazeCache.OnAvailable += new EventHandler(ModuleCache_Available);
            arcazeCache.Closed += new EventHandler(ModuleCache_Closed);
            arcazeCache.ModuleConnected += new EventHandler(ModuleCache_ModuleConnected);
            arcazeCache.ModuleRemoved += new EventHandler(ModuleCache_ModuleRemoved);
            arcazeCache.Enabled = Properties.Settings.Default.ArcazeSupportEnabled;
#endif

            mobiFlightCache.OnAvailable += new EventHandler(ModuleCache_Available);
            mobiFlightCache.Closed += new EventHandler(ModuleCache_Closed);
            mobiFlightCache.ModuleConnected += new EventHandler(ModuleCache_ModuleConnected);
            mobiFlightCache.ModuleRemoved += new EventHandler(ModuleCache_ModuleRemoved);
            mobiFlightCache.LookupFinished += new EventHandler(mobiFlightCache_LookupFinished);
            mobiFlightCache.IgnoredPortDetected += new EventHandler(ModuleCache_IgnoredOrBusyPortDetected);
            mobiFlightCache.BusyPortDetected += new EventHandler(ModuleCache_IgnoredOrBusyPortDetected);

            scriptRunner = new ScriptRunner(joystickManager, this.simConnectCache);
            OnSimAircraftChanged += scriptRunner.OnSimAircraftChanged;
            OnSimAircraftPathChanged += scriptRunner.OnSimAircraftPathChanged;

            timer.Tick += new EventHandler(timer_Tick);
            timer.Stopped += new EventHandler(timer_Stopped);
            timer.Started += new EventHandler(timer_Started);
            SetPollInterval(Properties.Settings.Default.PollInterval);

            autoConnectTimer.Interval = 10000;
            autoConnectTimer.Tick += new EventHandler(AutoConnectTimer_TickAsync);

            wizardTestTimer.Tick += (s, e) => ExecuteWizardTest();

            testModeTimer.Tick += new EventHandler(testModeTimer_Tick);
            SetTestModeInterval(Properties.Settings.Default.TestTimerInterval);

#if MOBIFLIGHT
            mobiFlightCache.OnButtonPressed += new ButtonEventHandler(mobiFlightCache_OnButtonPressed);
#endif
            joystickManager.SetHandle(handle);
            joystickManager.OnButtonPressed += new ButtonEventHandler(mobiFlightCache_OnButtonPressed);
            joystickManager.Connected += (sender, e) =>
            {
                joystickManager.Startup();
                OnJoystickConnectedFinished?.Invoke(sender, e);
            };

            OnMidiBoardConnectedFinished += (s, e) => { PublishConnectedDevices(); };
            OnJoystickConnectedFinished += (s, e) => { PublishConnectedDevices(); };

            midiBoardManager.OnButtonPressed += new ButtonEventHandler(mobiFlightCache_OnButtonPressed);
            midiBoardManager.Connected += (sender, e) =>
            {
                midiBoardManager.Startup();
                OnMidiBoardConnectedFinished?.Invoke(sender, e);
            };

            // Hold/Repeat/LongRelease delays are per config, not per physical button - collect
            // every distinct setting across all loaded config files.
            Func<InputEventArgs, List<ButtonTimings>> resolveButtonTimings = e =>
            {

                var timings = new List<ButtonTimings>();
                foreach (var executor in _inputEventExecutors.Values)
                {
                    timings.AddRange(executor.ResolveButtonTimingsPerConfig(e));
                }
                return timings.Distinct().ToList();
            };
            mobiFlightCache.SetButtonTimingsResolver(resolveButtonTimings);
            joystickManager.SetButtonTimingsResolver(resolveButtonTimings);
            midiBoardManager.SetButtonTimingsResolver(resolveButtonTimings);

            OnProjectChanged += (s, p) =>
            {
                ActiveConfigIndex = 0;
                InitInputEventExecutor();
                MessageExchange.Instance.Publish(p);
            };

            frontendUpdateTimer.Interval = 200;
            frontendUpdateTimer.Tick += FrontendUpdateTimer_Execute;

            mobiFlightCache.Start();
            InitializeFrontendSubscriptions();
        }

        public virtual void PublishConnectedDevices()
        {
            var connectedControllers = new List<Controller>();

            // Every detected controller is remembered, so it stays listed while it is disconnected.
            // HID controllers and MIDI boards register in their managers.
#if ARCAZE
            arcazeCache.getModuleInfo().ToList().ForEach(controller =>
            {
                ControllerSettings.RegisterDetectedController(controller.Serial, controller.Name, ControllerType.Arcaze, []);
                connectedControllers.Add(new Controller()
                {
                    Name = controller.Name,
                    Serial = controller.Serial,
                    Devices = arcazeCache.GetControllerDevices(controller.Serial)
                                         .ToList<DeviceReference>()
                });
            });
#endif

            mobiFlightCache.GetModules().ToList().ForEach(controller =>
            {
                var (vendorId, productId) = SerialPortMonitor.GetVendorAndProductId(controller.HardwareId);
                ControllerSettings.RegisterDetectedController(controller.Serial, controller.Name, ControllerType.MobiFlight, [], controller.Port);
                connectedControllers.Add(new Controller()
                {
                    Name = controller.Name,
                    Serial = controller.Serial,
                    Devices = controller.GetControllerDevices()
                                        .ToList(),
                    Firmware = CreateFirmware(controller.ToMobiFlightModuleInfo()),
                    DeviceConfiguration = CreateDeviceConfiguration(controller.Config, controller.Type),
                    Pins = controller.Board?.Pins,
                    ModuleLimits = controller.Board?.ModuleLimits,
                    CustomDeviceDefinitions = GetSupportedCustomDevices(controller.Board, CustomDevices.CustomDeviceDefinitions.GetAll()),
                    VendorId = vendorId,
                    ProductId = productId
                });
            });

            joystickManager.GetJoysticks().ToList().ForEach(controller =>
            {
                connectedControllers.Add(new Controller()
                {
                    Name = controller.Name,
                    Serial = controller.Serial,
                    Devices = controller.GetConnectedInputDevices()
                                        .Union(controller.GetAvailableOutputDevices())
                                        .ToList(),
                    VendorId = ToUsbIdHex(controller.UsbVendorId),
                    ProductId = ToUsbIdHex(controller.UsbProductId)
                });
            });

            midiBoardManager.GetMidiBoards().ToList().ForEach(controller =>
            {
                connectedControllers.Add(new Controller()
                {
                    Name = controller.Name,
                    Serial = controller.Serial,
                    Devices = controller.GetAvailableDevices()
                                        .Union(controller.GetAvailableOutputDevices())
                                        .ToList<DeviceReference>()
                });
            });

            connectedControllers.ForEach(controller =>
            {
                controller.ConnectionStatus = ConnectionStatus.Detected;
                controller.Enabled = true;
            });

            // Detected but not in use, e.g. disabled by the user or busy in another application
            var excludedControllers = joystickManager.GetExcludedJoysticks().Select(js => (js.Name, js.Serial, VendorId: ToUsbIdHex(js.UsbVendorId), ProductId: ToUsbIdHex(js.UsbProductId)))
                .Concat(midiBoardManager.GetExcludedMidiBoards().Select(mb => (mb.Name, mb.Serial, VendorId: (string)null, ProductId: (string)null)))
                .Select(c => new Controller { Name = c.Name, Serial = c.Serial, VendorId = c.VendorId, ProductId = c.ProductId, ConnectionStatus = ConnectionStatus.Detected, Enabled = false })
                .ToList();

            // Serial ports without MobiFlight firmware, including ignored ports (issue #1694)
            var knownControllers = ControllerSettings.GetAll();
            excludedControllers.AddRange(CreatePortControllers(mobiFlightCache.GetDetectedCompatibleModules().ToList(), knownControllers));

            // Seen before but currently not detected (issue #1694)
            var detectedSerials = connectedControllers.Concat(excludedControllers).Select(c => c.Serial).ToHashSet();
            var disconnectedControllers = knownControllers
                .Where(entry => !detectedSerials.Contains(entry.Key))
                .Select(entry => new Controller
                {
                    Name = entry.Value.Name,
                    Serial = entry.Key,
                    Port = entry.Value.Port ?? SerialNumber.GetPort(entry.Key),
                    ConnectionStatus = ConnectionStatus.Disconnected,
                    Enabled = entry.Value.Enabled
                });

            List<Controller> controllers = [.. connectedControllers, .. excludedControllers, .. disconnectedControllers];
            controllers.ForEach(controller => controller.FirmwareJob = FirmwareJobs.GetJob(controller.Serial));

            MessageExchange.Instance.Publish(new ConnectedControllers() { Controllers = controllers });
        }

        /// <summary>
        /// Updates the firmware of a MobiFlight board to the latest version of its board definition, as a firmware job (issue #1694)
        /// </summary>
        public virtual async Task UpdateFirmwareAsync(string serial)
        {
            var module = mobiFlightCache.GetModuleBySerial(serial);
            if (module is null)
            {
                Log.Instance.log($"Cannot update the firmware of unknown controller {serial}.", LogSeverity.Error);
                return;
            }

            await RunUpdateJobAsync(serial, module.Name, CreateFlashSteps(module, FirmwareUpdateStep.Create(module)));
        }

        /// <summary>
        /// Runs the update job and tells the frontend that it succeeded
        /// </summary>
        internal async Task RunUpdateJobAsync(string serial, string name, IReadOnlyList<FirmwareJobStep> steps)
        {
            await FirmwareJobs.RunAsync(serial, steps, name: name, onSucceeded: () =>
                MessageExchange.Instance.Publish(new FirmwareJobFinished { Serial = serial, ControllerSerial = serial, Step = FirmwareUpdateStep.Name }));
        }

        /// <summary>
        /// Installs the MobiFlight firmware of a board definition on a compatible microcontroller board, as a firmware job (issue #1694)
        /// </summary>
        /// <param name="serial">The port serial of the microcontroller board, e.g. "PORT-COM5"</param>
        /// <param name="mobiFlightType">The MobiFlight type of the firmware, as in <see cref="FirmwareOption.MobiFlightType"/></param>
        /// <param name="deviceConfig">The device configuration to upload after the firmware, as the board definition lists it
        /// in <see cref="Info.DeviceConfigs"/>; null to build your own</param>
        public virtual async Task InstallFirmwareAsync(string serial, string mobiFlightType, string deviceConfig)
        {
            var port = SerialNumber.GetPort(serial);
            var moduleInfo = mobiFlightCache.GetDetectedCompatibleModules().Find(m => m.Port == port && !m.HasMfFirmware());
            if (moduleInfo is null)
            {
                Log.Instance.log($"Cannot install the firmware on unknown controller {serial}.", LogSeverity.Error);
                return;
            }

            // the USB id of the microcontroller board and the MobiFlight type together find the board definition
            var boardDefinition = GetInstallableBoards(BoardDefinitions.GetBoardsByHardwareIdOrUsbVolumeLabel(moduleInfo.HardwareId))
                .Find(b => b.Info.MobiFlightType == mobiFlightType);
            if (boardDefinition is null)
            {
                Log.Instance.log($"Cannot install the firmware {mobiFlightType} on controller {serial}.", LogSeverity.Error);
                return;
            }

            // Like the classic controller settings: the board definition the user picked decides which firmware gets flashed
            var module = new MobiFlightModule(moduleInfo) { Board = boardDefinition };
            var steps = CreateInstallSteps(module, deviceConfig);
            if (steps is null)
            {
                Log.Instance.log($"Cannot install the device configuration {deviceConfig} on controller {serial}.", LogSeverity.Error);
                return;
            }

            await RunInstallJobAsync(serial, module, steps);
        }

        /// <summary>
        /// The steps that install the firmware, then the device configuration, if one was chosen
        /// </summary>
        /// <returns>The steps, or null if the board definition doesn't list the device configuration</returns>
        internal List<FirmwareJobStep> CreateInstallSteps(MobiFlightModule module, string deviceConfig)
        {
            string file = null;
            if (!string.IsNullOrEmpty(deviceConfig))
            {
                file = module.Board.GetDeviceConfigFilePath(deviceConfig);
                if (file is null) return null;
            }

            var steps = CreateFlashSteps(module, FirmwareUpdateStep.CreateInstall(module));
            if (file is not null) steps.Add(DeviceConfigurationUploadStep.Create(module, mobiFlightCache, () => Firmware.Config.LoadFromFile(file)));
            return steps;
        }

        /// <summary>
        /// The step that flashes the board, followed by the step that connects to it again: a board that keeps
        /// its port gets reconnected, and the job waits for a board whose port goes away while it is flashed
        /// </summary>
        internal List<FirmwareJobStep> CreateFlashSteps(MobiFlightModule module, FirmwareJobStep flashStep)
        {
            var stepAfterFlashing = FirmwareUpdateStep.PortGoesAwayWhileFlashing(module)
                ? WaitForControllerConnectStep.Create(module, mobiFlightCache)
                : ReconnectControllerStep.Create(module, mobiFlightCache);

            return [flashStep, stepAfterFlashing];
        }

        /// <summary>
        /// Removes the MobiFlight firmware from a MobiFlight controller, as a firmware job (issue #1694).
        /// The user is done with the controller in MobiFlight, so MobiFlight forgets it once the firmware is removed.
        /// </summary>
        public virtual async Task RemoveFirmwareAsync(string serial)
        {
            var module = mobiFlightCache.GetModuleBySerial(serial);
            if (module is null)
            {
                Log.Instance.log($"Cannot remove the firmware of unknown controller {serial}.", LogSeverity.Error);
                return;
            }

            await RunRemoveJobAsync(serial, module.Name, module.Port, CreateRemoveSteps(module));
        }

        /// <summary>
        /// The step that flashes the reset firmware. A board that keeps its port is then turned back into
        /// a compatible board; the regular detection adds a board whose port goes away while it is flashed.
        /// </summary>
        internal List<FirmwareJobStep> CreateRemoveSteps(MobiFlightModule module)
        {
            var removeStep = FirmwareUpdateStep.CreateRemove(module);
            if (FirmwareUpdateStep.PortGoesAwayWhileFlashing(module)) return [removeStep];

            return [removeStep, ClearFirmwareInfoStep.Create(module, mobiFlightCache)];
        }

        /// <summary>
        /// Runs the remove job. If it succeeded, forgets the controller and tells the frontend the serial of the port it became.
        /// </summary>
        internal async Task RunRemoveJobAsync(string serial, string name, string port, IReadOnlyList<FirmwareJobStep> steps)
        {
            await FirmwareJobs.RunAsync(serial, steps, name: name, onSucceeded: () =>
            {
                ControllerSettings.Remove(serial);
                PublishConnectedDevices();
                MessageExchange.Instance.Publish(new FirmwareJobFinished
                {
                    Serial = serial,
                    ControllerSerial = SerialNumber.CreatePortSerial(port),
                    Step = FirmwareUpdateStep.RemoveName
                });
            });
        }

        /// <summary>
        /// Runs the install job and tells the frontend the serial the controller got from its new firmware.
        /// The job moves to that serial once the firmware is installed.
        /// </summary>
        internal async Task RunInstallJobAsync(string serial, MobiFlightModule module, IReadOnlyList<FirmwareJobStep> steps)
        {
            // the firmware gives the board its serial, and the steps after it run for that serial;
            // the step tells the frontend whether a device configuration was uploaded
            var uploadedDeviceConfig = steps.Any(step => step.Name == DeviceConfigurationUploadStep.Name);
            var finishedStep = uploadedDeviceConfig ? DeviceConfigurationUploadStep.Name : FirmwareUpdateStep.InstallName;
            await FirmwareJobs.RunAsync(serial, steps, () => module.Serial, name: module.Name, onSucceeded: () =>
                MessageExchange.Instance.Publish(new FirmwareJobFinished { Serial = serial, ControllerSerial = module.Serial, Step = finishedStep }));
        }

        /// <summary>
        /// Uploads the edited devices to a MobiFlight board, as a firmware job (issue #1694)
        /// </summary>
        /// <param name="devices">All devices of the device configuration; an empty list removes every device from the board</param>
        public virtual async Task UploadDeviceConfigurationAsync(string serial, List<Firmware.BaseDevice> devices)
        {
            var module = mobiFlightCache.GetModuleBySerial(serial);
            if (module is null || devices is null)
            {
                Log.Instance.log($"Cannot upload the device configuration to {serial}: the {(module is null ? "controller is unknown" : "devices are missing")}.", LogSeverity.Error);
                return;
            }

            var step = DeviceConfigurationUploadStep.Create(module, mobiFlightCache, () => new Firmware.Config { Items = devices });
            await RunDeviceConfigurationJobAsync(serial, module.Name, [step]);
        }

        /// <summary>
        /// Runs the job that uploads the device configuration and tells the frontend that it succeeded
        /// </summary>
        internal async Task RunDeviceConfigurationJobAsync(string serial, string name, IReadOnlyList<FirmwareJobStep> steps)
        {
            await FirmwareJobs.RunAsync(serial, steps, name: name, onSucceeded: () =>
                MessageExchange.Instance.Publish(new FirmwareJobFinished { Serial = serial, ControllerSerial = serial, Step = DeviceConfigurationUploadStep.Name }));
        }

        /// <summary>
        /// Saves the edited devices of a MobiFlight board to a file (issue #1694)
        /// </summary>
        /// <param name="devices">All devices of the device configuration, also the ones that aren't uploaded yet</param>
        public virtual void SaveDeviceConfiguration(string serial, List<Firmware.BaseDevice> devices, string filePath)
        {
            var module = mobiFlightCache.GetModuleBySerial(serial);
            if (module is null || devices is null)
            {
                Log.Instance.log($"Cannot save the device configuration of {serial}: the {(module is null ? "controller is unknown" : "devices are missing")}.", LogSeverity.Error);
                return;
            }

            SaveDeviceConfiguration(module, devices, filePath);
        }

        /// <summary>
        /// Saves the devices with the type and the name of the board, and tells the frontend whether it worked
        /// </summary>
        internal static void SaveDeviceConfiguration(MobiFlightModule module, List<Firmware.BaseDevice> devices, string filePath)
        {
            var context = new Dictionary<string, string> { ["FileName"] = System.IO.Path.GetFileName(filePath) };
            try
            {
                new Firmware.Config { ModuleType = module.Type, ModuleName = module.Name, Items = devices }.SaveToFile(filePath);
                MessageExchange.Instance.Publish(new Notification { Event = "DeviceConfigurationSaved", Context = context });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to save the device configuration of {module.Name} to {filePath}: {ex.Message}", LogSeverity.Error);
                context["ErrorMessage"] = ex.Message;
                MessageExchange.Instance.Publish(new Notification { Event = "DeviceConfigurationSaveFailed", Context = context });
            }
        }

        /// <summary>
        /// Reads a device configuration from a file and sends it to the frontend (issue #1694).
        /// The board stays unchanged until the user uploads the devices.
        /// </summary>
        /// <param name="serial">The controller the file is opened for</param>
        public virtual void OpenDeviceConfiguration(string serial, string filePath)
        {
            try
            {
                var deviceConfiguration = CreateDeviceConfiguration(Firmware.Config.LoadFromFile(filePath));
                MessageExchange.Instance.Publish(new DeviceConfigurationOpened { Serial = serial, DeviceConfiguration = deviceConfiguration });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to open the device configuration {filePath}: {ex.Message}", LogSeverity.Error);
                MessageExchange.Instance.Publish(new Notification
                {
                    Event = "DeviceConfigurationOpenFailed",
                    Context = new Dictionary<string, string>
                    {
                        ["FileName"] = System.IO.Path.GetFileName(filePath),
                        ["ErrorMessage"] = ex.Message
                    }
                });
            }
        }

        /// <summary>
        /// Tries the failed firmware job of the controller with this serial again.
        /// The steps that succeeded before are skipped.
        /// </summary>
        public virtual Task RetryFirmwareJobAsync(string serial)
        {
            return FirmwareJobs.RetryAsync(serial);
        }

        /// <summary>
        /// The URL under which the frontend loads a file of the app folder, e.g. "/Boards/mobiflight_mega.png"
        /// </summary>
        /// <returns>The URL, or null if there's no file</returns>
        internal static string GetImageUrl(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            return "/" + path.Replace('\\', '/');
        }

        /// <summary>
        /// The board definitions whose firmware MobiFlight can install: MobiFlight, partner and community firmware (issue #1694)
        /// </summary>
        internal static List<Board> GetInstallableBoards(IEnumerable<Board> boards)
        {
            return boards
                .Where(b => b.Info.CanInstallFirmware && !string.IsNullOrEmpty(b.Info.LatestFirmwareVersion))
                .ToList();
        }

        /// <summary>
        /// The firmware MobiFlight can install on a compatible microcontroller board, for the install drawer
        /// </summary>
        internal static List<FirmwareOption> CreateFirmwareOptions(IEnumerable<Board> boards)
        {
            return GetInstallableBoards(boards)
                .Select(b => new FirmwareOption
                {
                    MobiFlightType = b.Info.MobiFlightType,
                    FriendlyName = b.Info.FriendlyName,
                    Version = b.Info.LatestFirmwareVersion,
                    PartnerLevel = b.PartnerLevel,
                    Community = b.Info.Community,
                    ImageUrl = GetImageUrl(b.Info.BoardPicturePath),
                    DeviceConfigs = b.Info.DeviceConfigs,
                    UsesBundledDeviceConfig = b.Info.UsesBundledDeviceConfig
                })
                .ToList();
        }

        /// <summary>
        /// Whether a firmware job runs. The detection of boards keeps running, so that a board whose port goes
        /// away while it is flashed is found again; the messages about new boards wait until the jobs are done.
        /// </summary>
        public bool FirmwareJobsRunning { get; private set; }

        // Like the classic controller settings, auto connect pauses while flashing
        private void OnFirmwareJobsRunningChanged(bool running)
        {
            FirmwareJobsRunning = running;
            if (running)
            {
                AutoConnectStop();
                return;
            }

            AutoConnectStart();
        }

        /// <summary>
        /// The device configuration of a MobiFlight board for the controller list. The multiplexer driver isn't a
        /// device of its own, the multiplexer devices carry its pins, so it is left out.
        /// </summary>
        /// <param name="moduleType">The type of the board, because the board doesn't store it in its configuration. A file has its own.</param>
        internal static Firmware.Config CreateDeviceConfiguration(Firmware.Config config, string moduleType = null)
        {
            if (config == null) return null;

            var deviceConfiguration = new Firmware.Config
            {
                ModuleType = moduleType ?? config.ModuleType,
                ModuleName = config.ModuleName,
                PowerSavingTime = config.PowerSavingTime
            };
            deviceConfiguration.Items.AddRange(config.Items.Where(device => device.Type != DeviceType.MultiplexerDriver));
            return deviceConfiguration;
        }

        /// <summary>
        /// The custom devices the firmware of the board supports, for the controller list
        /// </summary>
        /// <returns>The definitions, or null if the board supports none</returns>
        internal static List<CustomDevices.CustomDevice> GetSupportedCustomDevices(Board board, IEnumerable<CustomDevices.CustomDevice> definitions)
        {
            var supportedTypes = board?.Info?.CustomDeviceTypes;
            if (supportedTypes is null || supportedTypes.Count == 0) return null;

            return definitions.Where(definition => supportedTypes.Contains(definition.Info.Type)).ToList();
        }

        /// <summary>
        /// The firmware of a MobiFlight board for the controller list. An update counts as available in the same cases
        /// as at startup: MobiFlight can install firmware on the board, and the board's version is lower than the latest.
        /// </summary>
        internal static ControllerFirmware CreateFirmware(MobiFlightModuleInfo module)
        {
            var latest = module.Board?.Info?.LatestFirmwareVersion;
            var canInstallFirmware = module.Board?.Info?.CanInstallFirmware ?? false;
            return new ControllerFirmware
            {
                Current = module.Version,
                Latest = latest,
                UpdateAvailable = canInstallFirmware && !string.IsNullOrEmpty(latest) && module.FirmwareRequiresUpdate(),
                CanResetBoard = module.Board?.Info?.CanResetBoard ?? false
            };
        }

        /// <summary>
        /// How many of the boards have a firmware update available, by the same rule as the controller list.
        /// </summary>
        internal static int CountFirmwareUpdates(IEnumerable<MobiFlightModuleInfo> modules)
        {
            return modules.Count(m => CreateFirmware(m).UpdateAvailable);
        }

        /// <summary>
        /// The boards that can get MobiFlight firmware and show up in the controller list: enabled, not busy,
        /// without firmware, on a COM port.
        /// </summary>
        internal static List<MobiFlightModuleInfo> GetBoardsForFirmwareInstall(IEnumerable<MobiFlightModuleInfo> modules)
        {
            return modules
                .Where(m => m.Type != MobiFlightModule.TYPE_IGNORED
                            && m.Type != MobiFlightModule.TYPE_BUSYPORT
                            && m.FirmwareInstallPossible()
                            && (m.Port?.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        /// <summary>
        /// The USB vendor or product id of an HID controller as hex, like the serial port monitor reports it, e.g. "2341". Null if unknown.
        /// </summary>
        internal static string ToUsbIdHex(int id)
        {
            return id > 0 ? id.ToString("X4") : null;
        }

        /// <summary>
        /// Creates the controller list entries for compatible boards without MobiFlight firmware, for ignored ports and for busy ports.
        /// They have no serial yet, so the port identifies them. An ignored port shows the MobiFlight board that was disabled
        /// there, with its serial.
        /// A board in bootloader mode, e.g. a new Raspberry Pi Pico, shows up as a USB drive; its drive is its port.
        /// </summary>
        internal static List<Controller> CreatePortControllers(IEnumerable<MobiFlightModuleInfo> detectedModules, IReadOnlyDictionary<string, ControllerSettingsEntry> knownControllers)
        {
            return detectedModules
                .Where(m => !m.HasMfFirmware() && (IsSerialPort(m.Port) || IsBoardInBootloaderMode(m)))
                .Select(m => CreateDisabledBoardController(m, knownControllers) ?? CreatePortController(m))
                .ToList();
        }

        /// <summary>
        /// The disabled MobiFlight board last seen at this ignored port
        /// </summary>
        private static Controller CreateDisabledBoardController(MobiFlightModuleInfo ignoredPort, IReadOnlyDictionary<string, ControllerSettingsEntry> knownControllers)
        {
            var board = knownControllers.FirstOrDefault(entry => !entry.Value.Enabled && entry.Value.Port == ignoredPort.Port);
            if (board.Key is null) return null;

            var (vendorId, productId) = SerialPortMonitor.GetVendorAndProductId(ignoredPort.HardwareId);

            return new Controller
            {
                Name = board.Value.Name,
                Serial = board.Key,
                Port = ignoredPort.Port,
                ConnectionStatus = ignoredPort.ConnectionStatus,
                Enabled = false,
                VendorId = vendorId,
                ProductId = productId
            };
        }

        private static Controller CreatePortController(MobiFlightModuleInfo m)
        {
            var (vendorId, productId) = SerialPortMonitor.GetVendorAndProductId(m.HardwareId);
            return new Controller
            {
                Name = m.Board?.Info?.FriendlyName ?? m.Name,
                Serial = SerialNumber.CreatePortSerial(m.Port),
                Port = m.Port,
                ConnectionStatus = m.ConnectionStatus,
                Enabled = m.Type != MobiFlightModule.TYPE_IGNORED,
                // Ignoring works for serial ports only
                CanBeDisabled = IsBoardInBootloaderMode(m) ? false : null,
                VendorId = vendorId,
                ProductId = productId,
                FirmwareOptions = CreateFirmwareOptions(BoardDefinitions.GetBoardsByHardwareIdOrUsbVolumeLabel(m.HardwareId))
            };
        }

        private static bool IsSerialPort(string port)
        {
            return port?.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ?? false;
        }

        /// <summary>
        /// A board in bootloader mode shows up as a USB drive that its board definition knows by the volume label
        /// </summary>
        private static bool IsBoardInBootloaderMode(MobiFlightModuleInfo module)
        {
            return !IsSerialPort(module.Port) && module.Board?.UsbDriveSettings is not null;
        }

        /// <summary>
        /// Enables or disables a MobiFlight board or a compatible board by ignoring its port,
        /// like "Ignore COM port" in the classic MobiFlight settings (issue #1694).
        /// A MobiFlight board that is disconnected is disabled at the port it was last seen at.
        /// </summary>
        /// <returns><see langword="false"/> if the port of the controller is unknown.</returns>
        public virtual bool SetSerialPortControllerEnabled(string serial, bool enabled)
        {
            var port = GetSerialPort(serial);
            if (string.IsNullOrEmpty(port)) return false;

            // The board keeps its row while its port is ignored
            if (SerialNumber.IsMobiFlightSerial(serial)) ControllerSettings.SetEnabled(serial, enabled);

            mobiFlightCache.SetPortIgnored(port, !enabled);
            PublishConnectedDevices();
            return true;
        }

        /// <summary>
        /// Where the board is connected, or for a disconnected MobiFlight board, where it was last seen
        /// </summary>
        private string GetSerialPort(string serial)
        {
            if (SerialNumber.IsPortSerial(serial)) return SerialNumber.GetPort(serial);

            var connectedBoard = mobiFlightCache.GetModuleBySerial(serial);
            if (connectedBoard is not null) return connectedBoard.Port;

            return ControllerSettings.GetAll().GetValueOrDefault(serial)?.Port;
        }

        private void FrontendUpdateTimer_Execute(object sender, EventArgs e)
        {
            if (!updateFrontend) return;

            UpdateInputPreconditions();

            if (updatedValues.Count == 0) return;

            var list = new List<IConfigValueOnlyItem>();

            updatedValues.Keys.ToList().ForEach(key =>
            {
                if (!updatedValues.TryRemove(key, out var value))
                    return;

                list.Add(new ConfigValueOnlyItem(value));
            });

            MessageExchange.Instance.Publish(new ConfigValueRawAndFinalUpdate(list));
        }

        public void StartJoystickManager()
        {
            if (Properties.Settings.Default.EnableJoystickSupport)
            {
                joystickManager.Connect();
            }
        }

        public void StartMidiBoardManager()
        {
            if (Properties.Settings.Default.EnableMidiSupport)
            {
                midiBoardManager.Connect();
            }
        }

        /// <summary>
        /// Restarts HID controller handling so a changed EnableJoystickSupport setting takes effect.
        /// </summary>
        public virtual void RestartJoystickManager()
        {
            Log.Instance.log($"Restarting HID controller support (enabled: {Properties.Settings.Default.EnableJoystickSupport}).", LogSeverity.Info);
            joystickManager.Shutdown();
            StartJoystickManager();
            // Shutdown raises no event, so the frontend list needs an explicit update
            PublishConnectedDevices();
        }

        /// <summary>
        /// Restarts MIDI controller handling so a changed EnableMidiSupport setting takes effect.
        /// </summary>
        public virtual void RestartMidiBoardManager()
        {
            Log.Instance.log($"Restarting MIDI controller support (enabled: {Properties.Settings.Default.EnableMidiSupport}).", LogSeverity.Info);
            midiBoardManager.Shutdown();
            StartMidiBoardManager();
            // Shutdown raises no event, so the frontend list needs an explicit update
            PublishConnectedDevices();
        }

        private void InitializeFrontendSubscriptions()
        {
            // All OnUiThread below: they mutate ConfigItems, which UpdateInputPreconditions() (UI
            // thread, every 200ms) enumerates bare. Don't unmark without synchronizing ConfigItems first.
            MessageExchange.Instance.SubscribeOnUiThread<CommandUpdateConfigItem>((message) =>
            {
                HandleCommandUpdateConfigItem(message.Item, message.Change);
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandConfigBulkAction>((message) =>
            {
                if (message.Items == null || message.Items.Count == 0) return;

                var selectedGuids = new HashSet<string>(
                    message.Items.Select(item => item.GUID)
                );

                var affectedItems = ConfigItems
                    .Where(item => selectedGuids.Contains(item.GUID))
                    .ToList();
                if (affectedItems.Count == 0) return;

                switch (message.Action)
                {
                    case "delete":
                        _configListUndoManager.RecordConfigListDeleteUndo(affectedItems);
                        foreach (var item in affectedItems)
                        {
                            ConfigItems.Remove(item);
                        }
                        OnInputConfigSettingsChanged(this, null);
                        break;

                    case "toggle":
                        bool newActive = !affectedItems[0].Active;
                        _configListUndoManager.RecordConfigListToggleUndo(affectedItems);
                        foreach (var item in affectedItems)
                        {
                            item.Active = newActive;
                        }
                        break;

                    default:
                        return;
                }
                MessageExchange.Instance.Publish(new ConfigValueFullUpdate(ActiveConfigIndex, ConfigItems));
                OnConfigHasChanged?.Invoke(ConfigItems, null);
            });

            MessageExchange.Instance.Subscribe<CommandStepperCalibration>((message) =>
            {
                if (message.Action == StepperCalibrationAction.home)
                {
                    getMobiFlightModuleCache().ResetStepper(message.Controller.Serial, message.Stepper.Name);
                } else if (message.Action == StepperCalibrationAction.move)
                {
                    getMobiFlightModuleCache().MoveStepper(message.Controller, message.Stepper, message.Steps ?? 0);
                }
            });

            MessageExchange.Instance.Subscribe<CommandLcdDisplayPreview>((message) =>
            {
                PublishLcdDisplayPreview(message.Item as OutputConfigItem);
            });

            MessageExchange.Instance.Subscribe<CommandWatchController>((message) =>
            {
                watchedControllerSerial = string.IsNullOrEmpty(message.Serial) ? null : message.Serial;
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandConfigContextMenu>((message) =>
            {
                IConfigItem cfg;
                switch (message.Action)
                {
                    case CommandConfigContextMenuAction.duplicate:
                        int duplicateIndex = ConfigItems.FindIndex(
                             i => i.GUID == message.Item.GUID
                         );

                        if (duplicateIndex < 0) return;

                        var duplicatedItem = ConfigItems[duplicateIndex].Duplicate();

                        ConfigItems.Insert(duplicateIndex + 1, duplicatedItem);

                        // Track the duplicate, not the original.
                        _configListUndoManager.RecordConfigListDuplicateUndo(
                            duplicatedItem,
                            duplicateIndex + 1
                        );

                        break;

                    case CommandConfigContextMenuAction.test:
                        cfg = ConfigItems.Find(i => i.GUID == message.Item.GUID);
                        if (cfg == null || !(cfg is OutputConfigItem)) break;
                        var toggleTest = cfg.AreEqual(ConfigItemInTestMode);

                        try
                        {
                            ExecuteTestOff(ConfigItemInTestMode, true);
                        }
                        catch (Exception e)
                        {
                            Log.Instance.log(e.Message, LogSeverity.Error);
                        }

                        if (toggleTest)
                        {
                            return;
                        }

                        try
                        {
                            ExecuteTestOn(cfg as OutputConfigItem);
                        }
                        catch (Exception e)
                        {
                            Log.Instance.log($"Error during test mode execution: {cfg.Name}. {e.Message}", LogSeverity.Error);
                        }

                        return;

                    case CommandConfigContextMenuAction.testStart:
                        cfg = message.Item;
                        if (cfg == null || !(cfg is OutputConfigItem)) break;

                        // a value change on the same config keeps the device on
                        if (!IsSameTestTarget(ConfigItemInTestMode, cfg as OutputConfigItem))
                        {
                            try
                            {
                                ExecuteTestOff(ConfigItemInTestMode, true);
                            }
                            catch (Exception e)
                            {
                                Log.Instance.log(e.Message, LogSeverity.Error);
                            }
                        }

                        wizardTestConfig = cfg as OutputConfigItem;
                        ExecuteWizardTest();
                        // modifiers like Blink need continuous evaluation
                        wizardTestTimer.Interval = Properties.Settings.Default.TestTimerInterval;
                        wizardTestTimer.Start();

                        return;

                    case CommandConfigContextMenuAction.testStop:
                        cfg = message.Item;
                        if (cfg == null || !(cfg is OutputConfigItem)) break;

                        wizardTestTimer.Stop();
                        wizardTestConfig = null;

                        try
                        {
                            ExecuteTestOff(ConfigItemInTestMode, true);
                        }
                        catch (Exception e)
                        {
                            Log.Instance.log(e.Message, LogSeverity.Error);
                        }

                        try
                        {
                            ExecuteTestOff(cfg as OutputConfigItem, true);
                        }
                        catch (Exception e)
                        {
                            Log.Instance.log($"Error during test mode execution: {cfg.Name}. {e.Message}", LogSeverity.Error);
                        }

                        return;

                    default:
                        return;
                }

                MessageExchange.Instance.Publish(new ConfigValueFullUpdate(ActiveConfigIndex, ConfigItems));
                OnConfigHasChanged?.Invoke(ConfigItems, null);
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandResortConfigItem>((message) =>
            {
                bool hasNoItems =
                    message.Items == null || message.Items.Length == 0;

                bool isSourceIndexInvalid =
                    message.SourceFileIndex < 0 ||
                    message.SourceFileIndex >= Project.ConfigFiles.Count;

                bool isTargetIndexInvalid =
                    message.TargetFileIndex < 0 ||
                    message.TargetFileIndex >= Project.ConfigFiles.Count;

                if (hasNoItems || isSourceIndexInvalid || isTargetIndexInvalid)
                {
                    return;
                }

                int sourceIndex = message.SourceFileIndex;
                int targetIndex = message.TargetFileIndex;

                var sourceFile = Project.ConfigFiles[sourceIndex];
                var targetFile = Project.ConfigFiles[targetIndex];

                bool sameProfile = sourceIndex == targetIndex;

                var sourceBefore = sourceFile.ConfigItems.ToList();

                var targetBefore = sameProfile
                    ? sourceBefore
                    : targetFile.ConfigItems.ToList();

                var movedIds = new HashSet<string>(
                    message.Items.Select(item => item.GUID));

                var movedItems = sourceBefore
                    .Where(item => movedIds.Contains(item.GUID))
                    .ToList();

                if (movedItems.Count != movedIds.Count || movedIds.Count == 0)
                {
                    return;
                }

                if (!sameProfile && targetBefore.Any(item => movedIds.Contains(item.GUID)))
                {
                    return;
                }

                var sourceAfter = sourceBefore
                    .Where(item => !movedIds.Contains(item.GUID))
                    .ToList();

                var targetAfter = sameProfile
                    ? sourceAfter.ToList()
                    : targetBefore.ToList();

                int insertionIndex = Math.Max(
                    0,
                    Math.Min(message.NewIndex, targetAfter.Count));
                targetAfter.InsertRange(insertionIndex, movedItems);

                if (sameProfile)
                {
                    sourceAfter = targetAfter;
                }

                bool sourceChanged = !sourceBefore
                    .Select(item => item.GUID)
                    .SequenceEqual(
                        sourceAfter.Select(item => item.GUID));
                bool targetChanged = !sameProfile &&
                    !targetBefore
                        .Select(item => item.GUID)
                        .SequenceEqual(targetAfter.Select(item => item.GUID));
                if (!sourceChanged && !targetChanged)
                {
                    MessageExchange.Instance.Publish(
                        new ConfigValueFullUpdate(sourceIndex, sourceFile.ConfigItems));
                    return;
                }

                _configListUndoManager.RecordConfigListResortUndo(
                    sourceIndex,
                    targetIndex,
                    sourceBefore,
                    targetBefore);
                sourceFile.ConfigItems.Clear();
                sourceFile.ConfigItems.AddRange(sourceAfter);

                if (!sameProfile)
                {
                    targetFile.ConfigItems.Clear();
                    targetFile.ConfigItems.AddRange(targetAfter);
                }

                MessageExchange.Instance.Publish(
                    new ConfigValueFullUpdate(sourceIndex, sourceFile.ConfigItems));

                if (!sameProfile)
                {
                    MessageExchange.Instance.Publish(
                        new ConfigValueFullUpdate(targetIndex, targetFile.ConfigItems));
                }

                OnInputConfigSettingsChanged(this, null);

                OnConfigHasChanged?.Invoke(sourceFile.ConfigItems, null);
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandActiveConfigFile>((message) =>
            {
                ActiveConfigIndex = message.index;
                ClearConfigItemStatus();
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandFileContextMenu>((message) =>
            {
                if (message.Index < 0 || message.Index >= Project.ConfigFiles.Count)
                {
                    return;
                }

                var file = Project.ConfigFiles[message.Index];

                if (file == null) return;

                switch (message.Action)
                {
                    case CommandFileContextMenuAction.remove:
                        _configListUndoManager.RecordProfileDeleted(file, message.Index);

                        Project.ConfigFiles.RemoveAt(message.Index);

                        ActiveConfigIndex = Math.Min(
                            ActiveConfigIndex,
                            Math.Max(0, Project.ConfigFiles.Count - 1));

                        OnInputConfigSettingsChanged(this, null);
                        MessageExchange.Instance.Publish(Project);
                        return;
                    case CommandFileContextMenuAction.rename:
                        string newLabel = message.File?.Label;

                        if (newLabel == null || file.Label == newLabel)
                            return;

                        _configListUndoManager.RecordProfileRename(
                            file,
                            message.Index
                        );

                        file.Label = newLabel;
                        break;
                    case CommandFileContextMenuAction.export:
                        // this is not subscribed here
                        // see MainForm.cs for the subscription there.
                        // Exporting doesn't change the project.
                        return;
                    case CommandFileContextMenuAction.moveLeft:
                    case CommandFileContextMenuAction.moveRight:
                    case CommandFileContextMenuAction.move:
                        // Issue 3205, "move" is used by tab drag and drop
                        int targetIndex;
                        switch (message.Action)
                        {
                            case CommandFileContextMenuAction.moveLeft:
                                targetIndex = message.Index - 1;
                                break;
                            case CommandFileContextMenuAction.moveRight:
                                targetIndex = message.Index + 1;
                                break;
                            default:
                                if (message.TargetIndex == null) return;
                                targetIndex = message.TargetIndex.Value;
                                break;
                        }

                        if (targetIndex == message.Index) return;

                        bool isTargetIndexInvalid = targetIndex < 0 || targetIndex >= Project.ConfigFiles.Count;

                        if (isTargetIndexInvalid)
                        {
                            return;

                        }

                        _configListUndoManager.RecordProfileMoved(file, message.Index, targetIndex);
                        Project.ConfigFiles.Move(message.Index, targetIndex);
                        MessageExchange.Instance.Publish(Project);
                        return;

                    default:
                        return;
                }

                MessageExchange.Instance.Publish(Project);
                OnConfigHasChanged?.Invoke(this, null);
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandScanForInput>((message) =>
            {
                if (message.IsScanning)
                {
                    ScanForInputStart();
                }
                else
                {
                    ScanForInputStop();
                }
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandRefreshPresets>((message) =>
            {
                if (message.type == PresetType.PROSIM)
                {
                    RunProSimRefreshAndPublishAsync().ContinueWith(t =>
                    {
                        Log.Instance.log($"Error refreshing ProSim presets: {t.Exception?.GetBaseException().Message}", LogSeverity.Error);
                    }, TaskContinuationOptions.OnlyOnFaulted);
                }
                else if (message.type == PresetType.VJOY)
                {
                    PublishVJoyDefinitions();
                }
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandAddConfigItem>((message) =>
            {
                // A ConfigItem must belong to an existing profile.
                if (Project?.ConfigFiles == null || ActiveConfigIndex < 0 || ActiveConfigIndex >= Project.ConfigFiles.Count)
                {
                    Log.Instance.log("Cannot add ConfigItem: no active profile.", LogSeverity.Warn);
                    return;
                }

                IConfigItem item = message.Type == "InputConfig"
                    ? new InputConfigItem()
                    : new OutputConfigItem();

                item.GUID = Guid.NewGuid().ToString();
                item.Name = message.Name;
                item.Active = true;

                // Insert after the selected item if possible.
                var index = message.InsertAfterGuid == null
                    ? -1
                    : ConfigItems.FindIndex(i =>
                        i.GUID == message.InsertAfterGuid);

                var insertIndex = index == -1
                    ? ConfigItems.Count
                    : index + 1;

                ConfigItems.Insert(insertIndex, item);

                // Record the successfully added item.
                _configListUndoManager.RecordConfigListAddUndo(
                    item,
                    insertIndex
                );

                MessageExchange.Instance.Publish(
                    new ConfigValueFullUpdate(
                        ActiveConfigIndex,
                        ConfigItems
                    )
                );

                OnConfigHasChanged?.Invoke(item, null);
            });

            MessageExchange.Instance.SubscribeOnUiThread<CommandUndoConfigList>((message) =>
            {
                _configListUndoManager.UndoSteps(message.Steps);
            });
        }

        private void ScanForInputStop()
        {
            getMobiFlightModuleCache().OnButtonPressed -= ScanforInput_OnButtonPressed;
            GetJoystickManager().OnButtonPressed -= ScanforInput_OnButtonPressed;
            GetMidiBoardManager().OnButtonPressed -= ScanforInput_OnButtonPressed;
        }

        private void ScanForInputStart()
        {
            getMobiFlightModuleCache().OnButtonPressed += ScanforInput_OnButtonPressed;
            GetJoystickManager().OnButtonPressed += ScanforInput_OnButtonPressed;
            GetMidiBoardManager().OnButtonPressed += ScanforInput_OnButtonPressed;
        }

        private void ScanforInput_OnButtonPressed(object sender, InputEventArgs e)
        {
            if (!InputThresholdIsExceeded(e)) return;

            // Only the "positive" PRESS events matter for buttons
            if (e.InputType == DeviceType.Button)
            {
                if (e.Value != (int)MobiFlightButton.InputEvent.PRESS)
                    return;
            }

            var controller = e.Controller;

            MessageExchange.Instance.Publish(new ScanForInputResult() { Controller = controller, Device = e.Device });
            ScanForInputStop();
        }

        private bool InputThresholdIsExceeded(InputEventArgs e)
        {
            const int JoystickThreshold = 2000;
            const int AnalogInputThreshold = 20;

            var serial = e.Controller.Serial;

            if ((SerialNumber.IsJoystickSerial(serial) &&
                e.Device.Name.Contains(Joystick.AxisPrefix)) || e.InputType == DeviceType.AnalogInput)
            {
                if (ScanForInputThreshold.ContainsKey(serial + e.Device.Name))
                {
                    if (Math.Abs(e.Value - ScanForInputThreshold[serial + e.Device.Name]) < (SerialNumber.IsJoystickSerial(serial) ? JoystickThreshold : AnalogInputThreshold))
                    {
                        return false;
                    }
                }
                else
                {
                    ScanForInputThreshold[serial + e.Device.Name] = e.Value;
                    return false;
                }
            }

            return true;
        }

        public void HandleCommandUpdateConfigItem(ConfigItem item, string change = null)
        {
            bool isItemMissing = item == null;
            bool isProjectMissing = Project == null;

            bool isActiveConfigIndexInvalid =
                !isProjectMissing &&
                (ActiveConfigIndex < 0 ||
                 ActiveConfigIndex >= Project.ConfigFiles.Count);

            if (isItemMissing || isProjectMissing || isActiveConfigIndexInvalid)
            {
                return;
            }

            var file = Project.ConfigFiles[ActiveConfigIndex];

            var items = file.ConfigItems;

            int itemIndex = items.FindIndex(i => i.GUID == item.GUID);

            if (itemIndex < 0) return;

            var originalItem = items[itemIndex];

            if (originalItem.Equals(item)) return;

            bool isLatestCreation =
                _configListUndoManager.RecordConfigListItemEditUndo(
                    originalItem,
                    file,
                    itemIndex,
                    change
                );

            items[itemIndex] = item;

            MessageExchange.Instance.Publish(new ConfigValuePartialUpdate(item));

            OnInputConfigSettingsChanged(item, null);

            OnConfigHasChanged?.Invoke(new IConfigItem[] { item }, null);

            if (isLatestCreation)
            {
                OnConfigListCreationApplied?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ModuleCache_ModuleConnected(object sender, EventArgs e)
        {
            // A disabled board that shows up at a new port is disabled there too
            if (sender is MobiFlightModule board && IsDisabledMobiFlightBoard(board.Serial))
            {
                ControllerSettings.RegisterDetectedController(board.Serial, board.Name, ControllerType.MobiFlight, [], board.Port);
                SetSerialPortControllerEnabled(board.Serial, false);
                return;
            }

            TestModeStop();
            Stop();
            this.OnModuleConnected?.Invoke(sender, e);
            PublishConnectedDevices();
        }

        private bool IsDisabledMobiFlightBoard(string serial)
        {
            return SerialNumber.IsMobiFlightSerial(serial)
                && ControllerSettings.GetAll().GetValueOrDefault(serial)?.Enabled == false;
        }

        private void sim_AircraftChanged(object sender, string e)
        {
            if (sender is FSUIPCCacheInterface && (xplaneCache.IsConnected() || simConnectCache.IsConnected()))
            {
                Log.Instance.log($"Aircraft change detected from {sender} but X-Plane or SimConnect are connected. Ignoring name change", LogSeverity.Info);
                return;
            }

            Log.Instance.log($"Aircraft change detected: [{e}] ({sender.ToString()})", LogSeverity.Info);
            OnSimAircraftChanged?.Invoke(sender, e);
        }

        private void simConnect_AircraftPathChanged(object sender, string e)
        {
            Log.Instance.log($"Aircraft path changed: [{e}]", LogSeverity.Info);
            OnSimAircraftPathChanged?.Invoke(sender, e);
        }

        public Dictionary<String, MobiFlightVariable> GetAvailableVariables()
        {
            Dictionary<String, MobiFlightVariable> variables = new Dictionary<string, MobiFlightVariable>();
            if (Project.ConfigFiles.Count == 0 || ActiveConfigIndex >= Project.ConfigFiles.Count)
            {
                return variables;
            }

            return Project.ConfigFiles[ActiveConfigIndex].GetAvailableVariables();
        }

        public void HandleWndProc(ref Message m)
        {
            if (m.Msg == SimConnectMSFS.SimConnectCache.WM_USER_SIMCONNECT)
            {
                simConnectCache.ReceiveSimConnectMessage();
            }
        }

        private void simConnect_Closed(object sender, EventArgs e)
        {
            this.OnSimCacheClosed(sender, e);
        }

        private void simConnect_Connected(object sender, EventArgs e)
        {
            this.OnSimCacheConnected(sender, e);
        }

        private void simConnect_ConnectionLost(object sender, EventArgs e)
        {
            this.OnSimCacheConnectionLost(sender, e);
        }

        private void proSim_Closed(object sender, EventArgs e)
        {
            this.OnSimCacheClosed(sender, e);
        }

        private void proSim_Connected(object sender, EventArgs e)
        {
            // Reset retry state on successful connection
            _proSimConnectionAttempts = 0;
            _proSimConnectionDisabled = false;
            this.OnSimCacheConnected(sender, e);
            RunProSimRefreshAndPublishAsync().ContinueWith(t =>
            {
                Log.Instance.log($"Error refreshing ProSim data definitions after connect: {t.Exception?.GetBaseException().Message}", LogSeverity.Error);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        private async Task RunProSimRefreshAndPublishAsync()
        {
            var cache = GetProSimCache();
            if (!cache.IsConnected())
            {
                Log.Instance.log("Skipping ProSim refresh because the cache is not connected.", LogSeverity.Debug);
                return;
            }

            var refreshSuccessful = await cache.RefreshDataDefinitionsAsync().ConfigureAwait(false);
            if (!refreshSuccessful)
            {
                if (cache.GetDataRefDescriptions().Count == 0)
                {
                    Log.Instance.log("ProSim refresh did not complete successfully and no cached definitions are available, so nothing was published.", LogSeverity.Warn);
                    return;
                }

                Log.Instance.log("ProSim refresh did not complete successfully; publishing previously cached definitions.", LogSeverity.Warn);
            }

            PublishProSimDataRefDescriptions();
        }

        private void PublishProSimDataRefDescriptions()
        {
            var proSimCache = GetProSimCache();
            if (!proSimCache.IsConnected())
            {
                return; // Silently return if not connected
            }

            try
            {
                var _dataRefDescriptions = proSimCache.GetDataRefDescriptions();
                MessageExchange.Instance.Publish(new ProSimDataRefDefinitionUpdate()
                {
                    DataRefs = _dataRefDescriptions
                });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error retrieving ProSim dataref descriptions: {ex.Message}", LogSeverity.Error);
            }
        }

        private void PublishVJoyDefinitions()
        {
            try
            {
                var vJoyDefinitions = VJoy.VJoyHelper.GetAvailableVJoyDefinitions();
                MessageExchange.Instance.Publish(new VJoyDefinitionsUpdate()
                {
                    Definitions = vJoyDefinitions.ToArray()
                });
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error retrieving vJoy definitions: {ex.Message}", LogSeverity.Error);
            }
        }

        private void proSim_ConnectionLost(object sender, EventArgs e)
        {
            Log.Instance.log("ProSim connection lost.", LogSeverity.Warn);
            this.OnSimCacheConnectionLost(sender, e);
        }

        void mobiFlightCache_LookupFinished(object sender, EventArgs e)
        {
            OnInitialModuleLookupFinished?.Invoke(sender, e);
            PublishConnectedDevices();
        }

        public void SetPollInterval(int value)
        {
            timer.Interval = value;
            xplaneCache.UpdateFrequencyPerSecond = (int)Math.Round(1000f / value);
        }

        public void SetTestModeInterval(int value)
        {
            testModeTimer.Interval = value;
        }

        public bool SimConnected()
        {
            return fsuipcCache.IsConnected()
                || simConnectCache.IsConnected()
                || xplaneCache.IsConnected()
                || proSimCache.IsConnected()
                ;
        }

        public bool ModulesAvailable()
        {
#if MOBIFLIGHT
            return
#if ARCAZE
                arcazeCache.Available() ||
#endif
                mobiFlightCache.Available();
#endif
        }

        public void Start()
        {
            if (IsStarted()) return;

            InitInputEventExecutor();
            simConnectCache.Start();
            xplaneCache.Start();

            scriptRunner.Start();

            // the timer has to be enabled before the 
            // on start actions are executed
            // otherwise the input events will not be executed.
            timer.Start();
            frontendUpdateTimer.Start();

            // Now we can execute the on start actions
            OnStartActions();

            mobiFlightCache.StartKeepAwake();
        }

        private void InitInputEventExecutor()
        {
            _inputEventExecutors.Clear();

            if (Project == null || Project.ConfigFiles == null)
            {
                return;
            }

            foreach (var configFile in Project.ConfigFiles)
            {
                _inputEventExecutors[configFile] = new InputEventExecutor(
                    configFile.ConfigItems,
                    inputActionExecutionCache,
                    fsuipcCache,
                    simConnectCache,
                    xplaneCache,
                    mobiFlightCache,
                    proSimCache,
                    joystickManager,
                    arcazeCache
                );
            }
        }

        public void Stop()
        {
            if (IsStarted()) StopExecution();

            StopControllers();
        }

        // only exists while the config is being executed
        private void StopExecution()
        {
            timer.Stop();
            frontendUpdateTimer.Stop();

            isExecuting = false;
            scriptRunner.Stop();
            simConnectCache.Stop();
            xplaneCache.Stop();
            inputActionExecutionCache.Clear();
            ClearConfigItemStatus();
            ClearErrorMessages();
        }

        // always runs, because a freshly connected controller and
        // their display devices may show stale data;
        // each controller decides on its own whether there is anything to stop
        private void StopControllers()
        {
#if ARCAZE
            arcazeCache.Clear();
#endif
            mobiFlightCache.Stop();
            joystickManager.Stop();
            midiBoardManager.Stop();
        }

        private void ClearConfigItemStatus()
        {
            ConfigItems.ForEach(cfg =>
            {
                cfg?.Status?.Clear();
                cfg.Value = "";
                cfg.RawValue = "";
            });
        }

        public void AutoConnectStart()
        {
            autoConnectTimer.Start();
            AutoConnectTimer_TickAsync(null, null);
            Log.Instance.log("Started auto connect timer.", LogSeverity.Debug);
        }

        public void AutoConnectStop()
        {
            Log.Instance.log("Stopped auto connect timer.", LogSeverity.Debug);
            autoConnectTimer.Stop();
        }

        internal void OnInputConfigSettingsChanged(object sender, EventArgs e)
        {
                _inputEventExecutors.Values.ToList().ForEach(executor => executor.ClearCache());
        }

        internal void NotifyConfigListActionRecorded()
        {
            OnConfigListActionRecorded?.Invoke(
                this,
                EventArgs.Empty
            );
        }

        internal void NotifyConfigListActionUndone()
        {
            OnConfigListActionUndone?.Invoke(
                this,
                EventArgs.Empty
            );
        }

        internal void NotifyConfigListUndoChanged(object sender)
        {
            OnConfigHasChanged?.Invoke(sender, null);
        }

        public bool IsStarted()
        {
            return timer.Enabled;
        }

        public void TestModeStart()
        {
            if (TestModeIsStarted()) return;

            testModeTimer.Start();
            mobiFlightCache.StartKeepAwake();

            OnTestModeStarted?.Invoke(this, null);

            Log.Instance.log("Started test timer.", LogSeverity.Debug);
        }

        public void TestModeStop()
        {
            testModeTimer.Stop();
            wizardTestTimer.Stop();

            // make sure every device is turned off
            mobiFlightCache.Stop();
            ConfigItems.ForEach(cfg => cfg?.Status?.Clear());
            ConfigItemInTestMode = null;
            ClearErrorMessages();

            OnTestModeStopped?.Invoke(this, null);
            Log.Instance.log("Stopped test timer.", LogSeverity.Debug);
        }

        public bool TestModeIsStarted()
        {
            return testModeTimer.Enabled;
        }

#if ARCAZE
        public ArcazeCache getModuleCache()
        {
            return arcazeCache;
        }
#endif

#if MOBIFLIGHT
        public MobiFlightCache getMobiFlightModuleCache()
        {
            return mobiFlightCache;
        }
#endif

#if ARCAZE
        public ArcazeCache getModules()
        {
            return arcazeCache;
        }
#endif

        public JoystickManager GetJoystickManager()
        {
            return joystickManager;
        }

        public MidiBoardManager GetMidiBoardManager()
        {
            return midiBoardManager;
        }

        public List<IModuleInfo> GetAllConnectedModulesInfo()
        {
            List<IModuleInfo> result = new List<IModuleInfo>();
#if ARCAZE
            result.AddRange(arcazeCache.getModuleInfo());
#endif
            result.AddRange(mobiFlightCache.GetModuleInfo());
            return result;
        }

        /// <summary>
        /// Shuts down all managers and caches and stops all threads for safe shutdown.
        /// </summary>
        public void Shutdown()
        {
            scriptRunner.Shutdown();
            autoConnectTimer.Stop();
#if ARCAZE
            arcazeCache.Shutdown();
#endif

#if MOBIFLIGHT
            mobiFlightCache.Shutdown();
#endif
            fsuipcCache.Disconnect();

            simConnectCache.Disconnect();

            if (Properties.Settings.Default.EnableJoystickSupport)
            {
                joystickManager.Shutdown();
            }
            if (Properties.Settings.Default.EnableMidiSupport)
            {
                midiBoardManager.Shutdown();
            }

            OnSimAircraftChanged -= scriptRunner.OnSimAircraftChanged;
            OnSimAircraftPathChanged -= scriptRunner.OnSimAircraftPathChanged;

            this.OnShutdown?.Invoke(this, new EventArgs());
        }

#if ARCAZE
        public void updateModuleSettings(Dictionary<string, ArcazeModuleSettings> arcazeSettings)
        {

            arcazeCache.updateModuleSettings(arcazeSettings);
            arcazeCache.Shutdown();
        }
#endif

        /// <summary>
        /// the main method where the configuration is parsed and executed
        /// </summary>
        private void ExecuteConfig()
        {
            // this is kind of semaphore to prevent multiple execution
            // in fact I don't know if this needs to be done in C# 
            if (isExecuting)
            {
                Log.Instance.log("Config execution taking too long, skipping execution.", LogSeverity.Warn);
                AppTelemetry.Instance.TrackSimpleEvent("SkippingExecuteConfig");
                return;
            }
            // now set semaphore to true
            isExecuting = true;
            fsuipcCache.Clear();

#if ARCAZE
            arcazeCache.clearGetValues();
#endif
            foreach (var configFile in _project.ConfigFiles)
            {
                var executor = new ConfigItemExecutor(
                                                  configFile.ConfigItems,
                                                  arcazeCache,
                                                  fsuipcCache,
                                                  simConnectCache,
                                                  xplaneCache,
                                                  mobiFlightCache,
                                                  proSimCache,
                                                  joystickManager,
                                                  midiBoardManager,
                                                  inputActionExecutionCache,
                                                  ConfigItemInTestMode);

                foreach (var item in configFile.ConfigItems)
                {
                    var cfg = item as OutputConfigItem;
                    if (cfg == null || !cfg.Active) continue;

                    executor.Execute(cfg, updatedValues);
                }
            }

            isExecuting = false;
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void FsuipcCache_Closed(object sender, EventArgs e)
        {
            this.OnSimCacheClosed(sender, e);
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>        
        void FsuipcCache_Connected(object sender, EventArgs e)
        {
            this.OnSimCacheConnected(sender, e);
        }

        /// <summary>
        /// shows message to user and stops execution of timer
        /// </summary>
        void FsuipcCache_ConnectionLost(object sender, EventArgs e)
        {
            fsuipcCache.Disconnect();
            this.OnSimCacheConnectionLost(sender, e);
        }

        /// <summary>
        /// handler which sets the states of UI elements when timer gets started
        /// </summary>
        void timer_Started(object sender, EventArgs e)
        {
            OnStarted?.Invoke(this, new EventArgs());
        } //timer_Started()

        /// <summary>
        /// handler which sets the states of UI elements when timer gets stopped
        /// </summary>
        void timer_Stopped(object sender, EventArgs e)
        {
            OnStopped?.Invoke(this, new EventArgs());
        } //timer_Stopped

        /// <summary>
        /// Timer eventhandler
        /// </summary>        
        void timer_Tick(object sender, EventArgs e)
        {
            try
            {
                ExecuteConfig();
                this.OnExecute?.Invoke(this, new EventArgs());
            }
            catch (Exception ex)
            {
                // This catch block should rarely be hit because individual config errors are now handled within
                // ConfigItemExecutor (source read errors, modifier errors, precondition errors, device errors).
                // If we reach here, it's a critical system-level error, so stopping is appropriate to avoid
                // repeated failures.
                Log.Instance.log($"Critical error on config execution: {ex.Message}", LogSeverity.Error);
                Stop();
            }
        } //timer_Tick()

        private void ModuleCache_IgnoredOrBusyPortDetected(object sender, EventArgs e)
        {
            // Unlike a connected module, an ignored or busy port doesn't stop the execution, it only shows up in the controller list
            PublishConnectedDevices();
        }

        void ModuleCache_ModuleRemoved(object sender, EventArgs e)
        {
            //_disconnectArcaze();
            this.OnModuleRemoved(sender, e);
            Stop();
            PublishConnectedDevices();
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void ModuleCache_Closed(object sender, EventArgs e)
        {
            TestModeStop();
            this.OnShutdown?.Invoke(sender, e);
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void ModuleCache_Available(object sender, EventArgs e)
        {
            TestModeStop();
            Stop();
            this.OnModuleCacheAvailable?.Invoke(sender, e);
        }

        /// <summary>
        /// Attempts to connect to ProSim with retry limits and user settings
        /// </summary>
        private void TryConnectToProSim()
        {
            // Skip if already connected, auto-connect disabled, or connection disabled for this session
            if (proSimCache.IsConnected() || !Properties.Settings.Default.ProSimAutoConnectEnabled || _proSimConnectionDisabled)
            {
                return;
            }

            var maxRetries = Properties.Settings.Default.ProSimMaxRetryAttempts;

            if (_proSimConnectionAttempts < maxRetries)
            {
                // Only log if no other sim connections are active to avoid spam
                if (!simConnectCache.IsConnected() && !xplaneCache.IsConnected() && !fsuipcCache.IsConnected())
                {
                    Log.Instance.log($"Trying auto connect to sim via ProSim (attempt {_proSimConnectionAttempts + 1}/{maxRetries})", LogSeverity.Debug);
                }

                _proSimConnectionAttempts++;
                proSimCache.Connect();
            }
            else if (_proSimConnectionAttempts == maxRetries)
            {
                Log.Instance.log($"ProSim connection failed after {maxRetries} attempts. Disabling auto-connect for this session.", LogSeverity.Warn);
                _proSimConnectionDisabled = true;
            }
        }

        /// <summary>
        /// Resets ProSim retry state when connection is successful
        /// </summary>
        private void ResetProSimRetryStateOnSuccess()
        {
            if (proSimCache.IsConnected() && _proSimConnectionAttempts > 0)
            {
                Log.Instance.log("ProSim connection successful. Resetting retry counter.", LogSeverity.Debug);
                _proSimConnectionAttempts = 0;
                _proSimConnectionDisabled = false;
            }
        }

        /// <summary>
        /// auto connect timer handler which tries to automagically connect to FSUIPC and Arcaze Modules        
        /// </summary>
        /// <remarks>
        /// auto connect is only done if current timer is not running since we suppose that an established
        /// connection was already available before the timer was started
        /// </remarks>
        void AutoConnectTimer_TickAsync(object sender, EventArgs e)
        {
            if (_autoConnectTimerRunning) return;
            _autoConnectTimerRunning = true;

#if ARCAZE
            if (arcazeCache.Enabled && !arcazeCache.Available())
            {
                arcazeCache.connect();
            }
#endif

            // Try to connect to ProSim with retry limits and user settings
            TryConnectToProSim();

            // Reset retry counter if ProSim is connected
            ResetProSimRetryStateOnSuccess();

            // Check only for available sims if not in Offline mode.
            if (SimAvailable())
            {
                if (LastDetectedSim != FlightSim.FlightSimType)
                {
                    LastDetectedSim = FlightSim.FlightSimType;
                    OnSimAvailable?.Invoke(FlightSim.FlightSimType, null);
                }

                if (FlightSim.FlightSimType == FlightSimType.MSFS2020 && !simConnectCache.IsConnected())
                {
                    Log.Instance.log("Trying auto connect to sim via SimConnect (WASM)", LogSeverity.Debug);
                    simConnectCache.Connect();
                }

                if (FlightSim.FlightSimType == FlightSimType.XPLANE && !xplaneCache.IsConnected())
                {
                    Log.Instance.log("Trying auto connect to sim via XPlane", LogSeverity.Debug);
                    xplaneCache.Connect();
                }

                if (!fsuipcCache.IsConnected())
                {
                    if (!simConnectCache.IsConnected() && !xplaneCache.IsConnected())
                    {
                        // we don't want to spam the log
                        // in case we have an active connection
                        // through a different type
                        Log.Instance.log("Trying auto connect to sim via FSUIPC", LogSeverity.Debug);
                    }

                    fsuipcCache.Connect();
                }

                // we return here to prevent the disabling of the timer
                // so that autostart-feature can work properly
                _autoConnectTimerRunning = false;
                return;
            }
            else
            {
                if (LastDetectedSim != FlightSimType.NONE)
                {
                    OnSimUnavailable?.Invoke(LastDetectedSim, null);

                    if (LastDetectedSim == FlightSimType.XPLANE)
                    {
                        if (xplaneCache.IsConnected())
                        {
                            xplaneCache.Disconnect();
                            OnSimCacheConnectionLost?.Invoke(xplaneCache, EventArgs.Empty);
                        }
                    }

                    LastDetectedSim = FlightSimType.NONE;
                }
            }

            _autoConnectTimerRunning = false;
        } //autoConnectTimer_Tick()

        public bool SimAvailable()
        {
            return FlightSim.IsAvailable();
        }

        /// <summary>
        /// this is the test mode routine where we simply toggle output pins and displays to provide a way for checking if correct settings for display are used
        /// </summary>        
        /// <param name="sender"></param>
        /// <param name="args"></param>
        void testModeTimer_Tick(object sender, EventArgs args)
        {
            var OutputConfigItems = ConfigItems.Where(i => (i.GetType() == typeof(OutputConfigItem)) && i.Active && i.Device != null).ToList();
            if (OutputConfigItems.Count == 0) return;

            var lastTestedConfig = ConfigItemInTestMode;
            var lastTestedConfigIndex = OutputConfigItems.FindIndex(i => i.GUID == lastTestedConfig?.GUID);

            var currentIndex = (lastTestedConfigIndex + 1) % OutputConfigItems.Count;
            var currentConfig = OutputConfigItems[currentIndex];

            // Special case:
            // if we have only one config item and it is the same as the last tested one, we just toggle it off
            var toggleSingleConfig = (currentConfig.AreEqual(lastTestedConfig) && OutputConfigItems.Count == 1);

            if (lastTestedConfig?.Status?.ContainsKey(ConfigItemStatusType.Test) ?? false)
            {
                try
                {
                    ExecuteTestOff(lastTestedConfig as OutputConfigItem, true);
                    if (toggleSingleConfig)
                    {
                        return;
                    }
                }
                catch (IndexOutOfRangeException ex)
                {
                    String RowDescription = lastTestedConfig.Name;
                    Log.Instance.log($"Error during test mode execution: module not connected > {RowDescription}. {ex.Message}", LogSeverity.Error);
                    OnTestModeException(new Exception(i18n._tr("uiMessageTestModeModuleNotConnected")), new EventArgs());
                }
                catch (Exception ex)
                {
                    // TODO: refactor - check if we can stop the execution and this way update the interface accordingly too
                    String RowDescription = lastTestedConfig.Name;
                    Log.Instance.log($"Error during test mode execution: {RowDescription}. {ex.Message}", LogSeverity.Error);
                    OnTestModeException(ex, new EventArgs());
                }
            }

            if (!currentConfig.Status.ContainsKey(ConfigItemStatusType.Test))
            {
                try
                {
                    ExecuteTestOn(currentConfig as OutputConfigItem);
                }
                catch (IndexOutOfRangeException ex)
                {
                    String RowDescription = lastTestedConfig.Name;
                    Log.Instance.log($"Error during test mode execution: module not connected > {RowDescription}. {ex.Message}", LogSeverity.Error);
                    OnTestModeException(new Exception(i18n._tr("uiMessageTestModeModuleNotConnected")), new EventArgs());
                }
                catch (Exception ex)
                {
                    String RowDescription = currentConfig.Name;
                    Log.Instance.log($"Error during test mode execution: {RowDescription}. {ex.Message}", LogSeverity.Error);
                    OnTestModeException(ex, new EventArgs());
                }
            }
        }

        public void ExecuteTestOff(OutputConfigItem cfg, bool ResetConfigItemInTest)
        {
            if (!IsStarted() && !TestModeIsStarted())
            {
                // for the case that this is an individual test
                // without MobiFlight in Run-mode nor in test mode
                // only then we need to stop the keep awake messages
                mobiFlightCache.StopKeepAwake();
            }

            if (ResetConfigItemInTest)
                ConfigItemInTestMode = null;

            var executor = new ConfigItemExecutor(ConfigItems,
                                                  arcazeCache,
                                                  fsuipcCache,
                                                  simConnectCache,
                                                  xplaneCache,
                                                  mobiFlightCache,
                                                  proSimCache,
                                                  joystickManager,
                                                  midiBoardManager,
                                                  inputActionExecutionCache,
                                                  ConfigItemInTestMode);
            executor.ExecuteTestOff(cfg);
        }

        /// <summary>
        /// Checks if a new wizard test can update the running test without turning the device off first.
        /// The wizard sends the draft config again on every change, so the GUID alone is not enough:
        /// a different device, pin or digit would keep the previous one lit.
        /// </summary>
        internal static bool IsSameTestTarget(OutputConfigItem previous, OutputConfigItem next)
        {
            var isTestRunning = previous != null;
            var hasNewConfig = next != null;
            if (!isTestRunning || !hasNewConfig) return false;

            var isSameConfig = previous.GUID == next.GUID;
            var isSameController = previous.Controller?.Serial == next.Controller?.Serial;
            if (!isSameConfig || !isSameController) return false;

            var previousDevice = previous.Device;
            var nextDevice = next.Device;
            var hasBothDevices = previousDevice != null && nextDevice != null;
            if (!hasBothDevices) return previousDevice == nextDevice;

            var isSameDeviceType = previousDevice.GetType() == nextDevice.GetType();
            var isSameDevice = isSameDeviceType && previousDevice.Name == nextDevice.Name;
            if (!isSameDevice) return false;

            // Turning a stepper or servo off moves it, so setting changes on the same device just update it
            var turningOffMovesDevice = nextDevice is OutputConfig.Stepper || nextDevice is OutputConfig.Servo;
            if (turningOffMovesDevice) return true;

            var hasSameSettings = previousDevice.Equals(nextDevice);
            return hasSameSettings;
        }

        private void ExecuteWizardTest()
        {
            var cfg = wizardTestConfig;
            if (cfg == null) return;

            try
            {
                ExecuteTestOn(cfg);
            }
            catch (Exception e)
            {
                // stop to avoid logging on every tick
                wizardTestTimer.Stop();
                Log.Instance.log($"Error during test mode execution: {cfg.Name}. {e.Message}", LogSeverity.Error);
            }
        }

        /// <summary>
        /// Renders the LCD text for a draft config item with the same code that
        /// drives the hardware and publishes it for the config wizard preview.
        /// </summary>
        public void PublishLcdDisplayPreview(OutputConfigItem cfg)
        {
            if (!(cfg?.Device is OutputConfig.LcdDisplay lcdConfig)) return;

            // the connected display knows its size, otherwise we use the defaults (16x2)
            var serial = cfg.Controller?.Serial;
            var module = serial != null ? mobiFlightCache.GetModuleBySerial(serial) : null;
            var display = module
                ?.GetConnectedDevices(lcdConfig.Address)
                .OfType<MobiFlightLcdDisplay>()
                .FirstOrDefault() ?? new MobiFlightLcdDisplay();

            // during a test the references use their test values, like the test execution itself,
            // otherwise the live value of the referenced config, falling back to the test value
            var isTesting = ConfigItemInTestMode?.GUID == cfg.GUID;
            var replacements = cfg.ConfigRefs
                .Where(r => r.Active)
                .Select(r => new ConfigRefValue(r, isTesting
                    ? r.TestValue
                    : ConfigItems.Find(i => i.GUID == r.Ref)?.Value ?? r.TestValue))
                .ToList();

            var displayText = display.Apply(lcdConfig, cfg.Value, replacements);
            MessageExchange.Instance.Publish(LcdDisplayPreview.FromDisplayText(cfg.GUID, displayText, display.Cols));
        }

        public void ExecuteTestOn(OutputConfigItem cfg)
        {
            // for the case that this is an individual test
            // without MobiFlight in Run-mode nor in test mode
            // in all other cases it will already be running
            mobiFlightCache.StartKeepAwake();

            // The test state: only the referenced configs, each with its test value as current value.
            // Modifiers and display resolve the config references from it, like in a regular run.
            var referencedConfigsForTest = cfg.ConfigRefs
                .Where(r => r.Active)
                .Select(r =>
                {
                    var referencedConfig = ConfigItems.Find(i => i.GUID == r.Ref)?.Clone() as IConfigItem;
                    if (referencedConfig != null) referencedConfig.Value = r.TestValue;
                    return referencedConfig;
                })
                // a reference can point to a config that was deleted
                .Where(c => c != null)
                .ToList();

            var executor = new ConfigItemExecutor(referencedConfigsForTest,
                                                  arcazeCache,
                                                  fsuipcCache,
                                                  simConnectCache,
                                                  xplaneCache,
                                                  mobiFlightCache,
                                                  proSimCache,
                                                  joystickManager,
                                                  midiBoardManager,
                                                  inputActionExecutionCache,
                                                  ConfigItemInTestMode);
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            ConfigItemInTestMode = cfg;

            // the test panel and the LCD preview show the values of the test
            cfg.Status[ConfigItemStatusType.Test] = "TEST_EXECUTION";
            MessageExchange.Instance.Publish(new ConfigValueRawAndFinalUpdate(new ConfigValueOnlyItem(cfg)));
        }

        private void ClearErrorMessages()
        {
            MessageExchange.Instance.Publish(new ConfigValueFullUpdate(ActiveConfigIndex, ConfigItems));
        }

        private static void PublishInputEvent(InputEventArgs e)
        {
            var isButtonOrEncoder = e.InputType == DeviceType.Button || e.InputType == DeviceType.Encoder;
            MessageExchange.Instance.Publish(new InputEvent()
            {
                Serial = e.Controller.Serial,
                DeviceName = e.Device.Name,
                InputType = e.InputType,
                Event = isButtonOrEncoder ? e.GetEventActionLabel() : null,
                Value = e.Value
            });
        }

        private bool LogIfNotJoystickAxisOrJoystickAxisEnabled(String Serial, DeviceType type)
        {
            return (!Joystick.IsJoystickSerial(Serial) ||
                     (Joystick.IsJoystickSerial(Serial) && (type != DeviceType.AnalogInput || Log.Instance.LogJoystickAxis)));
        }

#if MOBIFLIGHT
        void mobiFlightCache_OnButtonPressed(object sender, InputEventArgs e)
        {
            var updatedInputValues = new Dictionary<string, IConfigItem>();
            var msgEventLabel = e.GetMsgEventLabel();
            var serial = e.Controller.Serial;

            // Synthetic (HOLD/REPEAT) events don't belong in this "an event was raised" log - see Execute() for those.
            var isSyntheticEvent = e.SyntheticDelayMs.HasValue;
            if (!isSyntheticEvent && LogIfNotJoystickAxisOrJoystickAxisEnabled(serial, e.Device.Type))
            {
                Log.Instance.log(msgEventLabel, LogSeverity.Info);
            }

            if (!isSyntheticEvent && serial == watchedControllerSerial)
            {
                PublishInputEvent(e);
            }

            foreach (var executor in _inputEventExecutors.Values)
            {
                try
                {
                    var updatedValues = executor.Execute(e, IsStarted());

                    updatedValues.Keys.ToList().ForEach(
                        k => updatedInputValues[k] = updatedValues[k]
                    );
                }
                catch (Exception ex)
                {
                    Log.Instance.log(
                        $"Error during input event execution: {ex.Message} - {msgEventLabel}",
                        LogSeverity.Error
                    );
                }
            }

            updatedInputValues.Keys.ToList().ForEach(k => this.updatedValues[k] = updatedInputValues[k]);
        }

        private void UpdateInputPreconditions()
        {
            foreach (var cfgItem in ConfigItems)
            {
                try
                {
                    if (!cfgItem.Active) continue;

                    var cfg = cfgItem as InputConfigItem;
                    // this is not a input config item
                    if (cfg == null) continue;

                    var originalCfg = cfgItem.Clone() as InputConfigItem;

                    ConnectorValue currentValue = new ConnectorValue();

                    if (!PreconditionChecker.CheckPrecondition(cfg, currentValue, ConfigItems, arcazeCache, mobiFlightCache))
                    {
                        cfg.Status[ConfigItemStatusType.Precondition] = "not satisfied";
                    }
                    else
                    {
                        cfg.Status.Remove(ConfigItemStatusType.Precondition);
                    }

                    ConfigRefChecker.UpdateStatus(cfg, ConfigItems);

                    if (!cfg.Status.SequenceEqual(originalCfg.Status))
                    {
                        updatedValues[cfg.GUID] = cfg;
                    }
                }
                catch (Exception ex)
                {
                    // probably the last row with no settings object 
                    continue;
                }
            }
        }
#endif

        public Dictionary<String, int> GetStatistics()
        {
            Dictionary<String, int> result = mobiFlightCache.GetStatistics();
            Dictionary<String, int> resultJoysticks = joystickManager.GetStatistics();
            Dictionary<String, int> resultMidiBoards = midiBoardManager.GetStatistics();

            foreach (String key in resultJoysticks.Keys)
            {
                result[key] = resultJoysticks[key];
            }
            foreach (String key in resultMidiBoards.Keys)
            {
                result[key] = resultMidiBoards[key];
            }

            result["arcazeCache.Enabled"] = 0;
#if ARCAZE
            if (arcazeCache.Enabled)
            {
                result["arcazeCache.Enabled"] = 1;
                result["arcazeCache.Count"] = arcazeCache.getModuleInfo().Count();
            }
#endif

            return result;
        }

        public SimConnectCacheInterface GetSimConnectCache()
        {
            return simConnectCache;
        }

        public FSUIPCCacheInterface GetFsuipcConnectCache()
        {
            return fsuipcCache;
        }

        public XplaneCacheInterface GetXPlaneConnectCache()
        {
            return xplaneCache;
        }

        public ProSim.ProSimCacheInterface GetProSimCache()
        {
            return proSimCache;
        }

        private void OnStartActions()
        {
            if (Properties.Settings.Default.AutoRetrigger)
            {
                var action = new RetriggerInputAction();
                action.execute(new CacheCollection()
                {
                    fsuipcCache = fsuipcCache,
                    simConnectCache = simConnectCache,
                    xplaneCache = xplaneCache,
                    proSimCache = proSimCache,
                    moduleCache = mobiFlightCache,
                    joystickManager = joystickManager,
                }, null, null);
            }
        }

        internal void OnMinimize(bool minimized)
        {
            updateFrontend = !minimized;
        }

        public void ResetProSimConnectionState()
        {
            _proSimConnectionAttempts = 0;
            _proSimConnectionDisabled = false;
            Log.Instance.log("ProSim connection retry state reset.", LogSeverity.Debug);
        }

        public void ConnectToProSim()
        {
            ResetProSimConnectionState();
            Log.Instance.log("Manual ProSim connection attempt.", LogSeverity.Info);
            proSimCache.Connect();
        }
    }
}