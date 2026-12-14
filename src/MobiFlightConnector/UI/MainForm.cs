using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
#if ARCAZE
#endif
using System.Runtime.InteropServices;
using MobiFlight.FSUIPC;
using System.Reflection;
using MobiFlight.UI.Dialogs;
using MobiFlight.UI.Forms;
using MobiFlight.SimConnectMSFS;
using MobiFlight.UpdateChecker;
using MobiFlight.Base;
using MobiFlight.xplane;
using MobiFlight.HubHop;
using System.Threading.Tasks;
using MobiFlight.InputConfig;
using Newtonsoft.Json;
using System.IO;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Outgoing;
using MobiFlight.BrowserMessages.Publisher;
using MobiFlight.BrowserMessages.Transport;
using System.Drawing;
using MobiFlight.BrowserMessages.Incoming.Handler;
using System.ComponentModel;
using MobiFlight.Controllers;
using MobiFlight.UI.StateBadge;
using MobiFlight.Base.LogAppender;
using MobiFlight.Base.Legacy;
using MobiFlight.BrowserMessages.Incoming.Handler;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Outgoing;
using System.Collections.ObjectModel;

namespace MobiFlight.UI
{
    public partial class MainForm : Form, IProjectToolbar, INotifyPropertyChanged
    {
        private delegate void UpdateAircraftCallback(string aircraftName);
        private delegate DialogResult MessageBoxDelegate(string msg, string title, MessageBoxButtons buttons, MessageBoxIcon icon);
        private delegate void VoidDelegate();

        private const string fileExtensionLoadFilter = "MobiFlight Files|*.mfproj;*.mcc|MobiFlight Project (*.mfproj)|*.mfproj|MobiFlight Connector Config (*.mcc)|*.mcc|ArcazeUSB Interface Config (*.aic) |*.aic";
        private const string fileExtensionSaveFilter = "MobiFlight Project (*.mfproj)|*.mfproj";
        private const double ZOOM_INCREMENT = 0.1; // 10% zoom increment/decrement
        private const double ZOOM_MINIMUM = 0.5;   // Minimum zoom level (50%)
        public static String Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        public static String VersionBeta = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(4);
        public static String Build = new System.IO.FileInfo(System.Reflection.Assembly.GetExecutingAssembly().Location).LastWriteTime.ToString("yyyyMMdd");
        private static int HUBHOP_UPDATE_DAYS = 7;

        private CmdLineParams cmdLineParams;
        private ExecutionManager execManager;
        private MessageServer messageServer;

        private long _projectChangeRevision = 0;

        private long _listSeriesRevision = -1;
        private int _listSeriesRemaining = 0;
        private bool _wasDirtyBeforeListSeries;

        protected Dictionary<string, string> AutoLoadConfigs = new Dictionary<string, string>();

        public event EventHandler<string> CurrentFilenameChanged;

        // Track whether there are any connected devices of the different types, to avoid unnecessary
        // array retrievals from execManager.
        private bool hasConnectedJoysticks = false;
        private bool hasConnectedMidiBoards = false;
        private bool hasConnectedModules = false;

        private bool IsMSFSRunning = false;
        private bool frontendReady = false;

        // we need this property to control global logging during unit tests
        protected virtual bool LogIsEnabled { get => true; }

        public ExecutionManager ExecutionManager
        {
            get { return execManager; }
        }

        private void InitializeUILanguage()
        {
            if (Properties.Settings.Default.Language != "")
            {
                var cultureInfo = Base.UiCultureResolver.FromSetting(Properties.Settings.Default.Language);
                System.Threading.Thread.CurrentThread.CurrentUICulture = cultureInfo;
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
            }
        }

        public bool InitialLookupFinished { get; private set; } = false;
        public bool SettingsDialogActive { get; private set; }

        public event EventHandler<Project> ProjectLoaded;

        private readonly LogAppenderFile logAppenderFile = new LogAppenderFile();
        private readonly MessageExchangeAppender frontendAppender = new Base.LogAppender.MessageExchangeAppender();

        private int StartupProgressValue = 0;

        private bool projectHasUnsavedChanges = false;
        public bool ProjectHasUnsavedChanges
        {
            get { return projectHasUnsavedChanges; }
            set
            {
                if (value == projectHasUnsavedChanges) return;
                projectHasUnsavedChanges = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(ProjectHasUnsavedChanges))
                );
            }
        }

        private CommandShutdownHandler commandShutdownHandler;

        private HubHopState hubHopState = new HubHopState();
        public HubHopState HubHopState
        {
            get { return hubHopState; }
            private set
            {
                if (value.AreEqual(hubHopState)) return;
                hubHopState = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(HubHopState))
                );
            }
        }

        public ControllerBindingService ControllerBindingService { get; protected set; }

        private ProjectListManager ProjectListManager { get; set; } = new ProjectListManager();

        private void InitializeLogging()
        {
            Log.Instance.AddAppender(logAppenderFile);
            Log.Instance.AddAppender(frontendAppender);

            ApplyLogSettings(Properties.Settings.Default);

            Log.Instance.log($"MobiFlight version {CurrentVersion()}", LogSeverity.Info);
            Log.Instance.log($"Logger initialized {Log.Instance.Severity}", LogSeverity.Info);
        }

        private void ApplyLogSettings(Properties.Settings settings)
        {
            // Logging is always enabled when running UI
            // During unit tests, we can disable logging by overriding LogIsEnabled
            Log.Instance.Enabled = LogIsEnabled;

            // Properties.Settings.Default.LogEnabled controls the visibility of the log panel

            Log.Instance.LogJoystickAxis = settings.LogJoystickAxis;
            try
            {
                Log.Instance.Severity = (LogSeverity)Enum.Parse(typeof(LogSeverity), settings.LogLevel, true);
            }
            catch (Exception e)
            {
                Log.Instance.Severity = LogSeverity.Info;
                Log.Instance.log("Unknown log level.", LogSeverity.Error);
            }
        }

        private static void SetCurrentWorkingDirectory()
        {
            // Get the full path of the executable
            string executablePath = Assembly.GetExecutingAssembly().Location;
            // Extract the directory
            string executableDirectory = Path.GetDirectoryName(executablePath);
            // Set the current directory to the executable's directory
            Directory.SetCurrentDirectory(executableDirectory);
        }

        private void InitializeSettings()
        {
            UpgradeSettingsFromPreviousInstallation();
            Properties.Settings.Default.SettingChanging += new System.Configuration.SettingChangingEventHandler(Default_SettingChanging);
            Properties.Settings.Default.SettingsSaving += (s, e) =>
            {
                ApplyLogSettings(Properties.Settings.Default);
                PublishSettings();
            };

            UpdateAutoLoadConfig();
            RestoreAutoLoadConfig();
            CurrentFilenameChanged += (s, e) =>
            {

            };

            // we trigger this once:
            // because on a full fresh start
            // there are no recent files which
            // could lead to a filename change
            UpdateAutoLoadMenu();
        }

        public MainForm()
        {
            // this shall happen before anything else
            InitializeFrontendSubscriptions();

            // Start messaging before InitializeComponent() creates FrontendPanel/WebViews below.
            InitializeMessaging();

            // set up the old winforms UI
            InitializeUILanguage();

            // then initialize components
            InitializeComponent();

            // make sure to use app path as working dir
            SetCurrentWorkingDirectory();

            // then restore settings
            InitializeSettings();

            // finally set up logging (based on settings)
            InitializeLogging();

            // Initialize python environment
            Scripts.PythonEnvironment.Initialize();

            // configure tracking correctly
            InitializeTracking();
        }

        /// <summary>Captures the UI SynchronizationContext and starts the message server. Overridden as a no-op in tests - see MainFormTests.TestableMainForm.</summary>
        protected virtual void InitializeMessaging()
        {
            if (System.Threading.SynchronizationContext.Current == null)
                System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Forms.WindowsFormsSynchronizationContext());
            MessageExchange.Instance.SetSynchronizationContext(System.Threading.SynchronizationContext.Current);

            InitializeMessageServer();
        }

        private void InitializeMessageServer()
        {
            var port = Properties.Settings.Default.FrontendWebSocketPort;

#if DEBUG
            var allowedOrigin = "http://localhost:5173";
#else
            var allowedOrigin = "https://mobiflight.app";
#endif

            messageServer = new MessageServer(port, allowedOrigin);

            try
            {
                messageServer.Start();
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to start frontend WebSocket server on port {port}: {ex.Message}", LogSeverity.Error);
                _showError("MobiFlight won't work correctly because the frontend WebSocket server failed to start. Please check that port " + port + " is not blocked by a firewall or already in use by another application.");

                return;
            }

            MessageExchange.Instance.SetPublisher(new WebSocketServerPublisher(messageServer));
        }

        private void InitializeFrontendSubscriptions()
        {
            // OnUiThread: drives the whole OnFrontendReady boot sequence, which touches WinForms
            // controls throughout. Remove as that boot sequence moves to React.
            MessageExchange.Instance.SubscribeOnUiThread<CommandFrontendState>((message) =>
            {
                if (message.Route != "/start" || message.State != CommandFrontendState.RouteState.Ready) return;

                if (!frontendReady)
                {
                    frontendReady = true;
                    OnFrontendReady(null, EventArgs.Empty);
                }
                else
                {
                    // Reconnect: re-push state without repeating the one-time boot.
                    PublishFullState();
                }
            });

            // OnUiThread: AddNewFileToProject / mergeToolStripMenuItem_Click touch WinForms state.
            MessageExchange.Instance.SubscribeOnUiThread<CommandAddConfigFile>((message) =>
            {
                if (message.Type == CommandAddConfigFileType.create)
                {
                    AddNewFileToProject(message.Label);
                }
                else if (message.Type == CommandAddConfigFileType.merge)
                {
                    mergeToolStripMenuItem_Click(null, null);
                }
            });

            // OnUiThread: OpenExportConfigFileDialog shows a WinForms dialog.
            // All other profile actions are handled in ExecutionManager.
            MessageExchange.Instance.SubscribeOnUiThread<CommandFileContextMenu>((message) =>
            {
                if (message.Action != CommandFileContextMenuAction.export) return;
                OpenExportConfigFileDialog(message.Index);
            });

            var commandMainMenuHandler = new CommandMainMenuHandler(this);

            // OnUiThread: opens dialogs / menu actions.
            MessageExchange.Instance.SubscribeOnUiThread<CommandMainMenu>((message) =>
            {
                commandMainMenuHandler.Handle(message);
            });

            commandShutdownHandler = new CommandShutdownHandler(this);

            MessageExchange.Instance.SubscribeOnUiThread<CommandShutdown>((message) =>
            {
                commandShutdownHandler.Handle(message);
            });

            var commandProjectToolbarHandler = new CommandProjectToolbarHandler(this);
            // OnUiThread: toolbar actions touch WinForms state.
            MessageExchange.Instance.SubscribeOnUiThread<CommandProjectToolbar>((message) =>
            {
                commandProjectToolbarHandler.Handle(message);
            });

            var commandUpdateSettingsHandler = new CommandUpdateSettingsHandler(() => execManager);
            MessageExchange.Instance.Subscribe<CommandUpdateSettings>((message) =>
            {
                commandUpdateSettingsHandler.Handle(message);
            });

            // OnUiThread: SetTitle touches Form.Text.
            MessageExchange.Instance.SubscribeOnUiThread<CommandDiscardChanges>((message) =>
            {
                ProjectHasUnsavedChanges = false;
                SetTitle("");
            });

            // Not OnUiThread: no WinForms/shared state, just URL validation + Process.Start.
            MessageExchange.Instance.Subscribe<CommandOpenLinkInBrowser>((message) =>
            {
                if (!message.Url.IsValidUrl() && !message.Url.IsValidEmailLink())
                {
                    Log.Instance.log($"Invalid URL: {message.Url}", LogSeverity.Warn);
                    return;
                }
                ProcessHelpers.OpenUrl(message.Url);
            });

            // OnUiThread: ProjectOrConfigFileHasChanged touches WinForms state.
            MessageExchange.Instance.SubscribeOnUiThread<CommandControllerBindingsUpdate>((message) =>
            {
                ControllerBindingService.UpdateControllerBindings(execManager.Project, message.Bindings);
                MessageExchange.Instance.Publish(execManager.Project);
                ProjectOrConfigFileHasChanged();
            });

            // OnUiThread: BeginAuthProcess/EndAuthProcess navigate and toggle Visible on the auth WebView.
            MessageExchange.Instance.SubscribeOnUiThread<CommandUserAuthentication>((message) =>
            {

                if (message.State == CommandUserAuthenticationState.started)
                {
                    frontendPanel1.BeginAuthProcess(message.Url);
                }

                // Only evaluate success if AuthProcess is still in progress.
                // Once the auth process is completed, we want to ignore any further messages.
                if (message.State == CommandUserAuthenticationState.success &&
                    frontendPanel1.AuthProcessInProgress)
                {
                    frontendPanel1.EndAuthProcess();

                    MessageExchange.Instance.Publish(new AuthenticationStatus()
                    {
                        Authenticated = message.Flow == CommandUserAuthenticationFlow.login
                    });
                }

                if (message.State == CommandUserAuthenticationState.cancelled || message.State == CommandUserAuthenticationState.error)
                {
                    frontendPanel1.EndAuthProcess();
                    MessageExchange.Instance.Publish(new AuthenticationStatus()
                    {
                        Authenticated = false
                    });
                }
            });
        }

        private void InitializeTracking()
        {
            AppTelemetry.Instance.Enabled = Properties.Settings.Default.CommunityFeedback;
        }

        private void MainForm_Load(object sender, EventArgs _)
        {
            ProjectLoaded += (s, project) =>
            {
                StopExecution();
                MessageExchange.Instance.Publish(project);
                CreateBindingStatusNotification(project);
            };

            PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ProjectHasUnsavedChanges))
                {
                    MessageExchange.Instance
                                   .Publish(new ProjectStatus { HasChanged = ProjectHasUnsavedChanges });
                }

                if (e.PropertyName == nameof(HubHopState))
                {
                    // This will trigger when we are replacing the entire HubHopState object
                    MessageExchange.Instance.Publish(HubHopState);
                }
            };

            // This will trigger when we are modifying individual properties of HubHopState
            HubHopState.PropertyChanged += (s, e) =>
            {
                MessageExchange.Instance.Publish(HubHopState);
            };

            RestoreWindowsPositionAndZoomLevel();
        }

        private void CreateBindingStatusNotification(Project project)
        {
            var bindings = project.ControllerBindings;

            if (bindings == null) return;

            var autoBoundControllers = bindings.Where(b => b.Status == ControllerBindingStatus.AutoBind).ToList();
            var manualRebindRequiredControllers = bindings.Where(b => b.Status == ControllerBindingStatus.RequiresManualBind).ToList();

            if (autoBoundControllers.Count > 0)
            {
                MessageExchange.Instance.Publish(new Notification()
                {
                    Event = "ControllerAutoBindSuccessful",
                    Context = new Dictionary<string, string>()
                    {
                        { "Count", autoBoundControllers.Count.ToString() },
                        { "Controllers", string.Join(", ", autoBoundControllers.Select(c => c.BoundController.Name)) }
                    }
                });
            }

            if (manualRebindRequiredControllers.Count > 0)
            {
                MessageExchange.Instance.Publish(new Notification()
                {
                    Event = "ControllerManualBindRequired",
                    Context = new Dictionary<string, string>()
                    {
                        { "Count", manualRebindRequiredControllers.Count.ToString() },
                        { "Controllers", string.Join(", ", manualRebindRequiredControllers.Select(c => c.OriginalController.Name).Distinct()) }
                    }
                });
            }
        }

        private async void MainForm_Shown(object sender, EventArgs e)
        {
            // Check for updates before loading anything else
            try
            {
                await AutoUpdateChecker.CheckForUpdate(true);
            } catch (Exception ex) {
                Log.Instance.log($"Error checking for updates: {ex.Message}", LogSeverity.Error);
            }
        }

        private async void OnFrontendReady(object sender, EventArgs e)
        {
            // Initialize the board configurations
            BoardDefinitions.LoadDefinitions();

            // Initialize the custom device configurations
            CustomDevices.CustomDeviceDefinitions.LoadDefinitions();
            cmdLineParams = new CmdLineParams(Environment.GetCommandLineArgs());
            InitializeExecutionManager();

            ControllerBindingService = new ControllerBindingService(execManager);

            connectedDevicesToolStripDropDownButton.DropDownDirection = ToolStripDropDownDirection.AboveRight;
            simStatusToolStripDropDownButton1.DropDownDirection = ToolStripDropDownDirection.AboveRight;
            toolStripAircraftDropDownButton.DropDownDirection = ToolStripDropDownDirection.AboveRight;

            SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.warning;
            SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.warning;
            FsuipcToolStripMenuItem.Image = Properties.Resources.warning;
            simConnectToolStripMenuItem.Image = Properties.Resources.warning;
            proSimToolStripMenuItem.Image = Properties.Resources.warning;
            nvanToolStripMenuItem.Image = Properties.Resources.warning;
            xPlaneDirectToolStripMenuItem.Image = Properties.Resources.warning;
            toolStripConnectedDevicesIcon.Image = Properties.Resources.warning;

#if ARCAZE
            _initializeArcazeModuleSettings();
#endif
            Update();
            Refresh();

            await PublishStartupState();
            OnStartupCompleted();
        }

        private void OnStartupCompleted()
        {
            if (Properties.Settings.Default.Started == 0)
            {
                OnFirstStart();
            }

            if (Properties.Settings.Default.Started > 0 && (Properties.Settings.Default.Started % 30 == 0))
            {
                OnRepeatedStart();
            }

            Properties.Settings.Default.Started = Properties.Settings.Default.Started + 1;
        }

        /// <summary>One-time boot tail - only ever called once, from OnFrontendReady.</summary>
        private async Task PublishStartupState()
        {
            // Let the frontend appender know that frontend is ready
            // so that we can dequeue available log messages
            frontendAppender.FrontendAvailable = true;

            updateNotifyContextMenu(false);

            // Reset the Title of the Main Window so that it displays the Version too.
            SetTitle("");

            StartupProgressValue = 0;
            MessageExchange.Instance.Publish(new StatusBarUpdate { Value = StartupProgressValue, Text = "Startup.Starting" });

            PublishSettings();
            await InitializeRecentProjectsListAsync();

            if (execManager == null) return;
            MessageExchange.Instance.Publish(execManager.Project);
        }

        /// <summary>
        /// Re-sends a snapshot of the app's current live state on a reconnect (backend restart,
        /// dev HMR, sleep/wake, network blip) - NOT the startup sequence. Excludes transient
        /// one-off events (Notification, OverlayState, AuthenticationStatus) and anything the
        /// 200ms tick already keeps current (ConfigValueRawAndFinalUpdate).
        /// </summary>
        private void PublishFullState()
        {
            PublishSettings();
            PublishProjectList();

            // Following messages all depend on an existing execManager instance.
            if (execManager == null) return;

            MessageExchange.Instance.Publish(execManager.Project);
            MessageExchange.Instance.Publish(new ProjectStatus { HasChanged = ProjectHasUnsavedChanges });
            UpdateExecutionState();
            execManager.PublishConnectedDevices();
            MessageExchange.Instance.Publish(new MobiFlightVariablesUpdate
            {
                Variables = execManager.GetAvailableVariables().Values.ToList()
            });
        }

        private async Task InitializeRecentProjectsListAsync()
        {
            // Subscribe to changes
            ProjectListManager.ProjectListChanged += (s, e) => PublishProjectList();

            // Initialize with ControllerBindingService
            await ProjectListManager.InitializeFromSettingsAsync(ControllerBindingService).ConfigureAwait(false);
        }

        private void PublishProjectList()
        {
            var projects = ProjectListManager?.GetProjects();
            MessageExchange.Instance.Publish(new RecentProjects() { Projects = projects });
        }

        private void PublishSettings()
        {
            MessageExchange.Instance.Publish(new Settings(Properties.Settings.Default));

            if (execManager == null) return;

            MessageExchange.Instance.Publish(new BrowserMessages.Outgoing.BoardDefinitions() { Definitions = BoardDefinitions.Boards });
            MessageExchange.Instance.Publish(new JoystickDefinitions() { Definitions = execManager.GetJoystickManager().Definitions });
            MessageExchange.Instance.Publish(new MidiControllerDefinitions() { Definitions = execManager.GetMidiBoardManager().Definitions.Values.ToList() });
        }

        private void InitializeExecutionManager()
        {
            execManager = new ExecutionManager(this.Handle);
            execManager.OnConfigHasChanged += OnConfigItemHasChanged;
            execManager.OnProjectChanged += ExecManager_OnProjectChanged;


            execManager.OnConfigListActionRecorded += (sender, args) =>
            {
                if (_listSeriesRemaining == 0 ||
                    _projectChangeRevision != _listSeriesRevision)
                {
                    // Start a new consecutive list-action series.
                    _wasDirtyBeforeListSeries =
                        ProjectHasUnsavedChanges;

                    _listSeriesRemaining = 0;
                }

                _listSeriesRemaining++;

                // OnConfigHasChanged will run after this event.
                _listSeriesRevision = _projectChangeRevision + 1;
            };

            execManager.OnConfigListActionUndone += (sender, args) =>
            {
                if (_listSeriesRemaining == 0)
                    return;

                // OnConfigHasChanged already ran for this Undo.
                if (_projectChangeRevision != _listSeriesRevision + 1)
                {
                    // Another change occurred. Keep the project dirty.
                    _listSeriesRemaining = 0;
                    return;
                }

                _listSeriesRemaining--;
                _listSeriesRevision = _projectChangeRevision;

                if (_listSeriesRemaining == 0)
                {
                    // All recorded list actions have been undone.
                    ProjectHasUnsavedChanges =
                        _wasDirtyBeforeListSeries;

                    SetProjectFilePathInTitle();
                }
            };

            execManager.OnConfigListCreationApplied += (sender, args) =>
            {
                if (_listSeriesRemaining > 0 &&
                    _projectChangeRevision == _listSeriesRevision + 1)
                {
                    // Applying changes to the most recently created
                    // item belongs to the same Add/Duplicate action.
                    _listSeriesRevision = _projectChangeRevision;
                }
            };

            execManager.OnExecute += new EventHandler(ExecManager_Executed);
            execManager.OnStopped += new EventHandler(ExecManager_Stopped);
            execManager.OnStarted += new EventHandler(ExecManager_Started);
            execManager.OnShutdown += new EventHandler(ExecManager_OnShutdown);
            execManager.OnTestModeStarted += (s, e) => UpdateExecutionState();
            execManager.OnTestModeStopped += (s, e) => UpdateExecutionState();

            execManager.OnSimAvailable += ExecManager_OnSimAvailable;
            execManager.OnSimUnavailable += ExecManager_OnSimUnavailable;
            execManager.OnSimCacheConnectionLost += new EventHandler(SimCache_ConnectionLost);
            execManager.OnSimCacheConnected += new EventHandler(SimCache_Connected);
            execManager.OnSimCacheClosed += new EventHandler(SimCache_Closed);
            execManager.OnSimAircraftChanged += ExecManager_OnSimAircraftChanged;

            // working hypothesis: we don't need this at all.
            // execManager.OnModuleCacheAvailable += new EventHandler(ModuleCache_Available);

            execManager.OnModuleConnected += new EventHandler(Module_Connected);
            execManager.OnModuleRemoved += new EventHandler(Module_Removed);
            execManager.OnInitialModuleLookupFinished += new EventHandler(ExecManager_OnInitialModuleLookupFinished);
            execManager.OnTestModeException += new EventHandler(execManager_OnTestModeException);
            execManager.OnJoystickConnectedFinished += ExecManager_OnJoystickConnectedFinished;
            execManager.OnMidiBoardConnectedFinished += ExecManager_OnMidiBoardConnectedFinished;

            // Now that the joystick and midi handlers are configured it's ok to start them
            execManager.StartJoystickManager();
            execManager.StartMidiBoardManager();

            execManager.SettingsDialogRequested += ExecManager_SettingsDialogRequested;
        }

        private void ExecManager_OnProjectChanged(object sender, Project e)
        {
            ProjectOrConfigFileHasChanged();
        }

        private void ProjectOrConfigFileHasChanged(bool updateControllerBindings = false)
        {
            _projectChangeRevision++;
            if (updateControllerBindings)
            {
                var currentControllerBindings = execManager.Project.ControllerBindings;
                var controllerBindings = ControllerBindingService.AnalyzeProjectBindings(execManager.Project);

                if ((currentControllerBindings == null && controllerBindings != null) ||
                    !controllerBindings.SequenceEqual(currentControllerBindings))

                {
                    execManager.Project.ControllerBindings = controllerBindings;
                    MessageExchange.Instance.Publish(
                        new ControllerBindingsUpdate() { Bindings = controllerBindings }
                    );
                }
            }

            // Publish the updated list of available variables
            var availableVars = execManager.GetAvailableVariables();
            MessageExchange.Instance.Publish(new MobiFlightVariablesUpdate()
            {
                Variables = availableVars.Values.ToList()
            });

            ProjectHasUnsavedChanges = true;
            SetProjectFilePathInTitle();
            UpdateAutoLoadMenu();
            UpdateAllConnectionIcons();
        }

        private void ExecManager_SettingsDialogRequested(object sender, EventArgs e)
        {
            // Show a modal dialog after the current event handler is completed, to avoid potential reentrancy caused by running a nested message loop in the WebView2 event handler.
            System.Threading.SynchronizationContext.Current.Post((_) =>
            {

                if (sender is MobiFlightModuleInfo)
                {
                    ShowSettingsDialog("mobiFlightTabPage", sender as MobiFlightModuleInfo, null, null);
                    return;
                }

                if (sender is string)
                {
                    ShowSettingsDialog(sender as string, null, null, null);
                    return;
                }

                // open the settings dialog without pre-selecting anything.
                ShowSettingsDialog(null, null, null, null);
            }, null);
        }

        private void RefreshConnectedDevicesIcon()
        {
            if (hasConnectedJoysticks || hasConnectedMidiBoards || hasConnectedModules)
            {
                toolStripConnectedDevicesIcon.Image = Properties.Resources.check;
            }
            else
            {
                toolStripConnectedDevicesIcon.Image = Properties.Resources.warning;
            }
        }

        private void ExecManager_OnJoystickConnectedFinished(object sender, EventArgs e)
        {
            // Joystick discovery continues on a background thread so that DirectInput
            // enumeration and initialization do not block the UI.
            if (InvokeRequired)
            {
                BeginInvoke(new EventHandler(ExecManager_OnJoystickConnectedFinished), sender, e);
                return;
            }

            joysticksToolStripMenuItem.DropDownItems.Clear();

            var joysticks = execManager.GetJoystickManager().GetJoysticks();

            if (joysticks.Count == 0)
            {
                var item = new ToolStripMenuItem(i18n._tr("uiNone"));
                item.Click += peripheralsToolStripMenuItemClick;
                joysticksToolStripMenuItem.DropDownItems.Add(item);

                hasConnectedJoysticks = false;
            }
            else
            {
                foreach (var joystick in joysticks)
                {
                    var item = new ToolStripMenuItem(joystick.Name);
                    item.Click += peripheralsToolStripMenuItemClick;
                    joysticksToolStripMenuItem.DropDownItems.Add(item);
                }

                hasConnectedJoysticks = true;
            }

            RefreshConnectedDevicesIcon();
        }

        private void ExecManager_OnMidiBoardConnectedFinished(object sender, EventArgs e)
        {
            MIDIDevicesToolStripMenuItem.DropDownItems.Clear();

            var devices = execManager.GetMidiBoardManager().GetMidiBoards();

            if (devices.Count == 0)
            {
                var item = new ToolStripMenuItem(i18n._tr("uiNone"))
                {
                    Enabled = true
                };
                item.Click += peripheralsToolStripMenuItemClick;
                MIDIDevicesToolStripMenuItem.DropDownItems.Add(item);

                hasConnectedMidiBoards = false;
            }
            else
            {
                foreach (var device in devices)
                {
                    var item = new ToolStripMenuItem(device.Name);
                    item.Click += peripheralsToolStripMenuItemClick;
                    MIDIDevicesToolStripMenuItem.DropDownItems.Add(item);
                }

                hasConnectedMidiBoards = true;
            }

            RefreshConnectedDevicesIcon();
        }

        private void ExecManager_OnSimAircraftChanged(object sender, string aircraftName)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new EventHandler<string>(ExecManager_OnSimAircraftChanged), new object[] { sender, aircraftName });
            }
            else
            {
                UpdateAircraft(aircraftName);
                CheckAutoRun();
            }
        }

        private void UpdateAircraft(String aircraftName)
        {
            if (aircraftName == "")
            {
                aircraftName = i18n._tr("uiLabelNoAircraftDetected.");
            }

            toolStripAircraftDropDownButton.Text = aircraftName;
            toolStripAircraftDropDownButton.DropDown.Enabled = true;

            var key = $"{FlightSim.FlightSimType}:{aircraftName}";

            if (!Properties.Settings.Default.AutoLoadLinkedConfig ||
                !AutoLoadConfigs.ContainsKey(key))
            {
                UpdateAutoLoadMenu();

                return;
            }

            var filename = AutoLoadConfigs[key];

            // we only really load the config if it is different from 
            // the current one.
            // the orphaned serials dialog would pop up multiple times
            // especially because we get two events sometimes:
            //      one coming from FSUIPC and
            //      one coming from SimConnect
            if (execManager.Project.FilePath == filename)
            {
                // we still have to update the menu correctly.
                UpdateAutoLoadMenu();
                return;
            }

            if (ProjectHasUnsavedChanges && MessageBox.Show(
                       i18n._tr("uiMessageConfirmDiscardUnsaved"),
                       i18n._tr("uiMessageConfirmDiscardUnsavedTitle"),
                       MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                saveToolStripButton_Click(this, new EventArgs());
            }

            Log.Instance.log($"Auto loading config for {aircraftName}", LogSeverity.Info);
            LoadConfig(filename);
        }

        private void OnRepeatedStart()
        {
            DonateDialog cfpForm = new DonateDialog();
            cfpForm.StartPosition = FormStartPosition.CenterParent;
            if (cfpForm.ShowDialog() == DialogResult.OK)
            {
                // we can track the click.
            }
            this.ForceToFront();
        }

        private void OnFirstStart()
        {
            int i = Properties.Settings.Default.Started;
            WelcomeDialog wd = new WelcomeDialog();
            wd.WebsiteUrl = $"https://github.com/MobiFlight/MobiFlight-Connector/releases/tag/{CurrentVersion()}";
            wd.ReleaseNotesClicked += (sender, e) =>
            {
                ProcessHelpers.OpenUrl($"https://github.com/MobiFlight/MobiFlight-Connector/releases/tag/{CurrentVersion()}");
            };

            wd.StartPosition = FormStartPosition.CenterParent;
            wd.Text = String.Format(wd.Text, DisplayVersion());
            wd.ShowDialog();
            this.ForceToFront();

            // MSFS2020
            WasmModuleUpdater updater = new WasmModuleUpdater();

            if (updater.AutoDetectCommunityFolder() && (updater.WasmModulesAreDifferent(updater.CommunityFolder) || updater.WasmModulesAreDifferent(updater.CommunityFolder2024)))
            {
                // MSFS2020 installed
                Msfs2020StartupForm msfsForm = new Msfs2020StartupForm();
                msfsForm.StartPosition = FormStartPosition.CenterParent;
                if (msfsForm.ShowDialog() == DialogResult.OK)
                {
                    InstallWasmModule();
                }
                this.ForceToFront();
            }

            // if the user is not participating yet, ask for permission
            if (!Properties.Settings.Default.CommunityFeedback)
            {
                CommunityFeedbackStartupForm cfpForm = new CommunityFeedbackStartupForm();
                cfpForm.StartPosition = FormStartPosition.CenterParent;
                if (cfpForm.ShowDialog() == DialogResult.OK)
                {
                    Properties.Settings.Default.CommunityFeedback = true;
                }
                this.ForceToFront();
            }
        }

        private void UpdateAllConnectionIcons()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(UpdateAllConnectionIconsAction));
            }
            else
            {
                UpdateAllConnectionIconsAction();
            }
        }

        private void UpdateAllConnectionIconsAction()
        {
            UpdateSimStatusIcon();
            UpdateSimConnectStatusIcon();
            UpdateXplaneDirectConnectStatusIcon();
            UpdateFsuipcStatusIcon();
            UpdateProSimStatusIcon();
            UpdateNvanStatusIcon();
            UpdateSeparatorInStatusMenu();
        }

        private void ConfigPanel_SettingsDialogRequested(object sender, EventArgs e)
        {
            MobiFlightModule module = (sender as MobiFlightModule);
            MobiFlightModuleInfo moduleInfo = null;

            if (module != null) moduleInfo = module.ToMobiFlightModuleInfo();

            ShowSettingsDialog("mobiFlightTabPage", moduleInfo, null, null);
        }

        private void OnConfigItemHasChanged(object sender, EventArgs e)
        {
            ProjectOrConfigFileHasChanged(true);
        }

        /// <summary>
        /// properly disconnects all connections to FSUIPC and Arcaze
        /// </summary>
        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            AppTelemetry.Instance.TrackShutdown();
            execManager?.Shutdown();
            SaveWindowPositionAndZoomLevel();
            Properties.Settings.Default.Save();
            runningStateBadge?.Dispose();
            messageServer?.Dispose();
        } //Form1_FormClosed

        private void SaveWindowPositionAndZoomLevel()
        {
            // Only save if not minimized or maximized, otherwise save RestoreBounds
            if (this.WindowState == FormWindowState.Normal)
            {
                Properties.Settings.Default.WindowLocation = this.Location;
                Properties.Settings.Default.WindowSize = this.Size;
            }
            else
            {
                Properties.Settings.Default.WindowLocation = this.RestoreBounds.Location;
                Properties.Settings.Default.WindowSize = this.RestoreBounds.Size;
            }

            if (this.WindowState != FormWindowState.Minimized)
            {
                Properties.Settings.Default.WindowState = this.WindowState;
            }

            Properties.Settings.Default.WindowZoomFactor = frontendPanel1.GetZoomFactor();
        }

        private void RestoreWindowsPositionAndZoomLevel()
        {
            if (Properties.Settings.Default.WindowZoomFactor >= 0.0)
            {
                frontendPanel1.SetZoomFactor(Properties.Settings.Default.WindowZoomFactor);
            }

            var proposedBounds = new Rectangle(Properties.Settings.Default.WindowLocation, Properties.Settings.Default.WindowSize);

            if (!IsOnScreen(proposedBounds)) return;

            // Restore window position and size
            if (Properties.Settings.Default.WindowSize.Width > 0 && Properties.Settings.Default.WindowSize.Height > 0)
            {
                this.StartPosition = FormStartPosition.Manual;
                this.Size = Properties.Settings.Default.WindowSize;
                this.Location = Properties.Settings.Default.WindowLocation;
            }

            this.WindowState = Properties.Settings.Default.WindowState;
        }

        private bool IsOnScreen(Rectangle rect)
        {
            return Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(rect));
        }

        void ExecManager_OnInitialModuleLookupFinished(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                this.Invoke(new EventHandler(ExecManager_OnInitialModuleLookupFinished), new object[] { sender, e });
                return;
            }

            StartupProgressValue = 70;
            MessageExchange.Instance.Publish(new StatusBarUpdate { Value = StartupProgressValue, Text = "Startup.CheckingFirmwareUpdates" });
            CheckForFirmwareUpdates();

            StartupProgressValue = 90;
            MessageExchange.Instance.Publish(new StatusBarUpdate { Value = StartupProgressValue, Text = "Startup.LoadingLastConfig" });
            _autoloadConfig();

            StartupProgressValue = 100;
            MessageExchange.Instance.Publish(new StatusBarUpdate { Value = StartupProgressValue, Text = "Startup.Finished" });

            CheckForWasmModuleUpdate();

            UpdateAllConnectionIcons();

            UpdateStatusBarModuleInformation();

            // Track config loaded event
            AppTelemetry.Instance.TrackStart();

            InitialLookupFinished = true;

            // Now we are done with all initialization stuff
            // and now we are ready to look for sims
            execManager.AutoConnectStart();

            // delay the HubHop presets download 
            // so that we can display the toast correctly
            Task.Delay(5000).ContinueWith(_ =>
            {
                if (IsDisposed || Disposing) return;
                CheckForHubhopUpdate();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void CheckForHubhopUpdate()
        {

            //Skipping HubHop download for PR Version
            var CurVersion = Assembly.GetExecutingAssembly().GetName().Version;
            if (CurVersion.IsDevOrPullRequestBuild())
            {
                Log.Instance.log("Skipping HubHop download since this is an unreleased build.", LogSeverity.Info);
                return;
            }

            if (!WasmModuleUpdater.HubHopPresetsPresent())
            {
                DownloadHubHopPresets();
                return;
            }

            var lastModification = WasmModuleUpdater.HubHopPresetTimestamp();
            UpdateHubHopTimestampInStatusBar(lastModification);

            HubHopState.LastUpdate = lastModification;

            if (lastModification > DateTime.UtcNow.AddDays(-HUBHOP_UPDATE_DAYS))
                return;

            if (!Properties.Settings.Default.HubHopAutoCheck)
                return;

            HubHopState.ShouldUpdate = true;
            HubHopState.Result = "Pending";
        }

        private void CheckForWasmModuleUpdate()
        {
            WasmModuleUpdater updater = new WasmModuleUpdater();

        }

        void CheckForFirmwareUpdates()
        {
            MobiFlightCache mfCache = execManager.getMobiFlightModuleCache();

            List<MobiFlightModuleInfo> modules = mfCache.GetDetectedCompatibleModules();
            List<MobiFlightModule> modulesForUpdate = new List<MobiFlightModule>();
            List<MobiFlightModuleInfo> modulesForFlashing = new List<MobiFlightModuleInfo>();

            foreach (MobiFlightModule module in mfCache.GetModules())
            {
                if (module.Board.Info.CanInstallFirmware)
                {
                    if (module.FirmwareRequiresUpdate())
                    {
                        // Update needed!!!
                        modulesForUpdate.Add(module);
                    }
                }
            }

            foreach (MobiFlightModuleInfo moduleInfo in modules)
            {
                if (moduleInfo.Type == "Ignored") continue;
                if (moduleInfo.Type == MobiFlightModule.TYPE_BUSYPORT) continue;

                if (moduleInfo.FirmwareInstallPossible())
                {
                    modulesForFlashing.Add(moduleInfo);
                }
            }

            if (Properties.Settings.Default.FwAutoUpdateCheck && (modulesForFlashing.Count > 0 || modulesForUpdate.Count > 0))
            {
                if (!MobiFlightFirmwareUpdater.IsValidArduinoIdePath(Properties.Settings.Default.ArduinoIdePathDefault))
                {
                    ArduinoIdePathForm idePath = new ArduinoIdePathForm();
                    idePath.StartPosition = FormStartPosition.CenterParent;
                    if (idePath.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }
                }
            }

            if (modulesForUpdate.Count > 0)
            {
                PerformFirmwareUpdateProcess(modulesForUpdate);
            }

            // this is only for non mobiflight boards
            if (Properties.Settings.Default.FwAutoUpdateCheck && modulesForFlashing.Count > 0)
            {
                PerformFirmwareInstallProcess(modulesForFlashing);
            }
        }

        private void PerformFirmwareInstallProcess(MobiFlightModuleInfo module)
        {
            PerformFirmwareInstallProcess(new List<MobiFlightModuleInfo>() { module });
        }
        private void PerformFirmwareInstallProcess(List<MobiFlightModuleInfo> modulesForFlashing)
        {
            TimeoutMessageDialog tmd = new TimeoutMessageDialog();
            tmd.StartPosition = FormStartPosition.CenterParent;
            tmd.DefaultDialogResult = DialogResult.Cancel;
            tmd.Message = i18n._tr("uiMessageUpdateArduinoOkCancel");
            tmd.Text = i18n._tr("uiMessageUpdateOldFirmwareTitle");

            if (tmd.ShowDialog() == DialogResult.OK)
            {
                if (ShowSettingsDialog("mobiFlightTabPage", null, modulesForFlashing, null) == System.Windows.Forms.DialogResult.OK)
                {
                }
            }
            else
            {
                tmd.StartPosition = FormStartPosition.CenterParent;
                tmd.DefaultDialogResult = DialogResult.Cancel;
                tmd.Message = i18n._tr("uiMessageUpdateArduinoFwAutoDisableYesNo");
                tmd.Text = i18n._tr("Hint");

                if (tmd.ShowDialog() == DialogResult.OK)
                {
                    Properties.Settings.Default.FwAutoUpdateCheck = false;
                }
            }
        }

        private void PerformFirmwareUpdateProcess(MobiFlightModule module)
        {
            PerformFirmwareUpdateProcess(new List<MobiFlightModule>() { module });
        }

        private void PerformFirmwareUpdateProcess(List<MobiFlightModule> modulesForUpdate)
        {
            TimeoutMessageDialog tmd = new TimeoutMessageDialog();
            tmd.StartPosition = FormStartPosition.CenterParent;
            tmd.DefaultDialogResult = DialogResult.Cancel;
            tmd.Message = i18n._tr("uiMessageUpdateOldFirmwareOkCancel");
            tmd.Text = i18n._tr("uiMessageUpdateOldFirmwareTitle");

            if (tmd.ShowDialog() == DialogResult.OK)
            {
                if (ShowSettingsDialog("mobiFlightTabPage", null, null, modulesForUpdate) == System.Windows.Forms.DialogResult.OK)
                {
                }
            }
        }

        public DialogResult ShowSettingsDialog(String SelectedTab, MobiFlightModuleInfo SelectedBoard, List<MobiFlightModuleInfo> BoardsForFlashing, List<MobiFlightModule> BoardsForUpdate)
        {
            SettingsDialog dlg = new SettingsDialog(execManager);
            dlg.StartPosition = FormStartPosition.CenterParent;
            execManager.OnModuleConnected += dlg.UpdateConnectedModule;
            execManager.OnModuleRemoved += dlg.UpdateRemovedModule;

            switch (SelectedTab)
            {
                case "mobiFlightTabPage":
                    dlg.tabControl1.SelectedTab = dlg.mobiFlightTabPage;
                    break;
                case "ArcazeTabPage":
                    dlg.tabControl1.SelectedTab = dlg.ArcazeTabPage;
                    break;
                case "peripheralsTabPage":
                    dlg.tabControl1.SelectedTab = dlg.peripheralsTabPage;
                    break;
            }
            if (SelectedBoard != null)
                dlg.PreselectedBoard = SelectedBoard;

            if (BoardsForFlashing != null)
                dlg.MobiFlightModulesForFlashing = BoardsForFlashing;

            if (BoardsForUpdate != null)
                dlg.MobiFlightModulesForUpdate = BoardsForUpdate;

            SettingsDialogActive = true;
            MessageExchange.Instance.Publish(new OverlayState() { Visible = true });

            var dialogResult = dlg.ShowDialog();
            execManager.OnModuleConnected -= dlg.UpdateConnectedModule;
            execManager.OnModuleRemoved -= dlg.UpdateRemovedModule;
            SettingsDialogActive = false;

            // Update status bar and new frontend
            UpdateStatusBarModuleInformation();
            execManager.PublishConnectedDevices();
            MessageExchange.Instance.Publish(new OverlayState() { Visible = false });

            return dialogResult;
        }

        // this performs the update of the existing user settings 
        // when updating to a new MobiFlight Version
        private void UpgradeSettingsFromPreviousInstallation()
        {
            // Perform upgrade step after version update
            if (Properties.Settings.Default.UpgradeRequired)
            {
                try
                {
                    Properties.Settings.Default.Upgrade();

                    // Perform optional one-time migration step coming from NET4.8 to NET10
                    UserSettingsMigration.MigrateLegacySettingsIfNeeded();
                }
                catch
                {
                    // If the properties file is corrupted for some reason catch the exception and
                    // reset back to a default version.
                    Properties.Settings.Default.Reset();
                }

                // mark the upgrade as complete so that we don't do this again next time
                Properties.Settings.Default.UpgradeRequired = false;

                Properties.Settings.Default.StartedTotal += Properties.Settings.Default.Started;
                Properties.Settings.Default.Started = 0;
                Properties.Settings.Default.Save();
            }
        }

        public async void checkForUpdateToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {

                await AutoUpdateChecker.CheckForUpdate();
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Error checking for updates: {ex.Message}", LogSeverity.Error);
            }
        }

        void execManager_OnTestModeException(object sender, EventArgs e)
        {
            StopExecution();
            var errorMessage = (sender as Exception)?.Message ?? "An error occurred during test mode";
            ShowNotification("TestModeException", new Dictionary<string, string>() { { "ErrorMessage", errorMessage } }, errorMessage);
        }

        void Default_SettingChanging(object sender, System.Configuration.SettingChangingEventArgs e)
        {
            if (e.SettingName == "TestTimerInterval")
            {
                execManager.SetTestModeInterval((int)e.NewValue);
            }

            if (e.SettingName == "PollInterval")
            {
                // set FSUIPC update interval
                execManager.SetPollInterval((int)e.NewValue);
            }

            if (e.SettingName == "CommunityFeedback")
            {
                AppTelemetry.Instance.Enabled = Properties.Settings.Default.CommunityFeedback;
            }

        }

        private void _autoloadConfig()
        {
            if (cmdLineParams.ConfigFile != null)
            {
                if (!System.IO.File.Exists(cmdLineParams.ConfigFile))
                {
                    MessageBox.Show(
                                i18n._tr("uiMessageCmdParamConfigFileDoesNotExist") + "\r" + cmdLineParams.ConfigFile,
                                i18n._tr("Hint"),
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Exclamation,
                                MessageBoxDefaultButton.Button1);
                    return;
                }
                else
                {
                    LoadConfig(cmdLineParams.ConfigFile);
                    return;
                }
            }

            _autoloadLastConfig();
        }

        /// <summary>
        /// Returns the first file path from the list of recent files that currently exists on disk.
        /// </summary>
        /// <remarks>This method checks the list of recent files stored in application settings and
        /// returns the first one that is present on the file system. If the recent files list is empty or all files
        /// have been deleted or moved, the method returns null.
        /// 
        /// The method got extracted for simpler unit testing.
        /// </remarks>
        /// <returns>A string containing the path of the first existing recent file, or null if no recent files exist or none of
        /// the files are found.</returns>
        internal string GetFirstExistingRecentFileOrNull()
        {
            return Properties.Settings.Default.RecentFiles?.Cast<string>().ToList()?.FirstOrDefault(f => File.Exists(f));
        }

        private void _autoloadLastConfig()
        {
            var recentFile = null as string;
            try
            {
                // use the recent files from application settings
                // creating the list with ToList() will be fast
                // and prevent timing issues compared to using the ProjectListManager
                recentFile = GetFirstExistingRecentFileOrNull();
                if (recentFile == null) return;

            }
            catch (Exception ex)
            {
                Log.Instance.log($"Looking for most recent config file failed: {ex.Message}", LogSeverity.Error);
            }

            // LoadConfig handles exceptions on its own
            // and shows appropriate messages to the user
            LoadConfig(recentFile);
        }

#if ARCAZE
        private void _initializeArcazeModuleSettings()
        {
            if (!Properties.Settings.Default.ArcazeSupportEnabled) return;

            Dictionary<string, ArcazeModuleSettings> settings = execManager.getModuleCache().GetArcazeModuleSettings();
            List<string> serials = new List<string>();

            // get all currently connected devices
            // add 'em to the list
            foreach (IModuleInfo arcaze in execManager.getModuleCache().getModuleInfo())
            {
                serials.Add(arcaze.Serial);
            }

            // and now verify that all modules that are connected
            // really are configured
            // show message box if not
            if (settings.Keys.Intersect(serials).ToArray().Count() != serials.Count)
            {
                if (MessageBox.Show(
                                i18n._tr("uiMessageModulesNotConfiguredYet"),
                                i18n._tr("Hint"),
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Exclamation,
                                MessageBoxDefaultButton.Button1) == System.Windows.Forms.DialogResult.OK)
                {
                    if (ShowSettingsDialog("ArcazeTabPage", null, null, null) == System.Windows.Forms.DialogResult.OK)
                    {
                    }
                }
            }

            execManager.updateModuleSettings(execManager.getModuleCache().GetArcazeModuleSettings());
        }
#endif

        private void Module_Connected(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                this.Invoke(new EventHandler(Module_Connected), new object[] { sender, e });
                return;
            }
            UpdateStatusBarModuleInformation();

            // During initial lookup we are showing the panel
            // and we would like to display some progress information
            if (!InitialLookupFinished)
            {
                StartupProgressValue = 50;
                var progressIncrement = (75 - StartupProgressValue) / 2;
                StartupProgressValue += progressIncrement;
                MessageExchange.Instance.Publish(new StatusBarUpdate { Value = StartupProgressValue, Text = "Startup.ScanningControllers" });
                return;
            }

            var module = (sender as MobiFlightModule);
            if (module == null) return;

            // When we open the settings dialog
            // many of these module connected events
            // are on purpose because we are 
            // flashing & resetting modules
            // in such cases we don't want the auto-detect feature
            if (SettingsDialogActive) return;

            // This board is not flashed yet
            if (module.ToMobiFlightModuleInfo()?.FirmwareInstallPossible() ?? false)
            {
                // We can install firmware on this device but the user
                // has asked us not to auto scan devices so we bail
                if (!Properties.Settings.Default.FwAutoUpdateCheck) return;

                PerformFirmwareInstallProcess(module.ToMobiFlightModuleInfo());
                return;
            }

            // The board already has MF firmware
            if (!module.FirmwareRequiresUpdate()) return;

            PerformFirmwareUpdateProcess(module);
        }

        void Module_Removed(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                this.Invoke(new EventHandler(Module_Removed), new object[] { sender, e });
                return;
            }
            // _disconnectArcaze();
            UpdateStatusBarModuleInformation();

            // Todo: Show this error outside of the context of firmware update
            // _showError(string.Format(i18n._tr("uiMessageModuleRemoved"), (sender as MobiFlightModuleInfo)?.Name ?? "Unknown", (sender as MobiFlightModuleInfo)?.Port ?? "???"));
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void ExecManager_OnShutdown(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                this.Invoke(new EventHandler(ExecManager_OnShutdown), new object[] { sender, e });
                return;
            }
            UpdateStatusBarModuleInformation();
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void ModuleCache_Available(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                this.Invoke(new EventHandler(ModuleCache_Available), new object[] { sender, e });
                return;
            }
            UpdateStatusBarModuleInformation();
        }

        /// <summary>
        /// Returns true if the run button should be enabled based on various MobiFlight states.
        /// </summary>
        private bool RunIsAvailable()
        {
            return
                // We are not already running
                !execManager.IsStarted() && !execManager.TestModeIsStarted();
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>
        void SimCache_Closed(object sender, EventArgs e)
        {
            if (sender.GetType() == typeof(SimConnectCache))
            {
                UpdateSimConnectStatusIcon();
            }
            else if (sender.GetType() == typeof(XplaneCache))
            {
                UpdateXplaneDirectConnectStatusIcon();
            }
            else if (sender.GetType() == typeof(Fsuipc2Cache))
            {
                UpdateFsuipcStatusIcon();
            }
            else if (sender is ProSim.ProSimCacheInterface)
            {
                UpdateProSimStatusIcon();
            }
            else if (sender is Nvan.NvanCacheInterface)
            {
                UpdateNvanStatusIcon();
            }

            UpdateSeparatorInStatusMenu();

            SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.warning;

            // Stop execution manager?
        }

        private void ExecManager_OnSimAvailable(object sender, EventArgs e)
        {
            FlightSimType flightSim = (FlightSimType)sender;

            switch (flightSim)
            {
                case FlightSimType.MSFS2020:
                    SimProcessDetectedToolStripMenuItem.Text = "MSFS Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
                    IsMSFSRunning = true;
                    break;

                case FlightSimType.FS9:
                    SimProcessDetectedToolStripMenuItem.Text = "FS2004 Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
                    break;

                case FlightSimType.FSX:
                    SimProcessDetectedToolStripMenuItem.Text = "FSX Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
                    break;

                case FlightSimType.P3D:
                    SimProcessDetectedToolStripMenuItem.Text = "P3D Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
                    break;

                case FlightSimType.XPLANE:
                    SimProcessDetectedToolStripMenuItem.Text = "X-Plane Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
                    break;

                case FlightSimType.UNKNOWN:
                    SimProcessDetectedToolStripMenuItem.Text = "Unkown Detected";
                    SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.module_unknown;
                    break;

                default:
                    SimProcessDetectedToolStripMenuItem.Text = "Undefined";
                    break;
            }
            SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.check;
        }

        private void ExecManager_OnSimUnavailable(object sender, EventArgs e)
        {
            FlightSimType flightSim = (FlightSimType)sender;

            SimProcessDetectedToolStripMenuItem.Text = "No sim running.";
            SimProcessDetectedToolStripMenuItem.Image = Properties.Resources.warning;
            IsMSFSRunning = false;

            UpdateAllConnectionIcons();
        }

        /// <summary>
        /// updates the UI with appropriate icon states
        /// </summary>        
        void SimCache_Connected(object sender, EventArgs e)
        {
            // Typically the information in this static object is correct
            // only in the case of FSUIPC it might actually be not correct
            // because we can have a native connection and a fsuipc connection at the same time
            FlightSimConnectionMethod CurrentConnectionMethod = FlightSim.FlightSimConnectionMethod;
            FlightSimType CurrentFlightSimType = FlightSim.FlightSimType;

            if ((sender as CacheInterface).IsConnected())
            {
                // Can be triggered from ProSim GraphQL observable subscription, so need to invoke on UI thread
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() =>
                    {
                        SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.check;
                    }));
                }
                else
                {
                    SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.check;
                }

                Log.Instance.log($"Connected to {FlightSim.SimNames[CurrentFlightSimType]}. [{FlightSim.SimConnectionNames[CurrentConnectionMethod]}].", LogSeverity.Info);
            }

            if (sender.GetType() == typeof(SimConnectCache) && FlightSim.FlightSimType == FlightSimType.MSFS2020)
            {
                SimProcessDetectedToolStripMenuItem.Text = "MSFS Detected";

                if ((sender as SimConnectCache).IsSimConnectConnected())
                {
                    simConnectToolStripMenuItem.Text = "SimConnect OK. Waiting for WASM Module. (MSFS)";
                    Log.Instance.log("Connected to SimConnect (MSFS).", LogSeverity.Info);
                }

                if ((sender as SimConnectCache).IsConnected())
                {
                    simConnectToolStripMenuItem.Text = "WASM Module (MSFS)";
                    simConnectToolStripMenuItem.Image = Properties.Resources.check;
                    simConnectToolStripMenuItem.Enabled = true;
                    Log.Instance.log("Connected to WASM Module (MSFS).", LogSeverity.Info);

                    if (!execManager.GetFsuipcConnectCache().IsConnected())
                    {
                        UpdateFsuipcStatusIcon();
                    }
                }

                UpdateSimConnectStatusIcon();

                AppTelemetry.Instance.TrackFlightSimConnected(FlightSim.FlightSimType.ToString(), FlightSimConnectionMethod.SIMCONNECT.ToString());
                Log.Instance.log($"{FlightSim.SimNames[FlightSim.FlightSimType]} detected. [{FlightSim.SimConnectionNames[FlightSim.FlightSimConnectionMethod]}].", LogSeverity.Info);
            }
            else if (sender.GetType() == typeof(XplaneCache) && FlightSim.FlightSimType == FlightSimType.XPLANE)
            {
                SimProcessDetectedToolStripMenuItem.Text = "X-Plane Detected";
                if ((sender as XplaneCache).IsConnected())
                {
                    UpdateXplaneDirectConnectStatusIcon();
                    xPlaneDirectToolStripMenuItem.Text = FlightSim.SimConnectionNames[FlightSim.FlightSimConnectionMethod].ToString();
                    xPlaneDirectToolStripMenuItem.Image = Properties.Resources.check;
                    xPlaneDirectToolStripMenuItem.Enabled = true;
                }

                AppTelemetry.Instance.TrackFlightSimConnected(FlightSim.FlightSimType.ToString(), FlightSimConnectionMethod.XPLANE.ToString());
                Log.Instance.log($"{FlightSim.SimNames[FlightSim.FlightSimType]} detected. [{FlightSim.SimConnectionNames[FlightSim.FlightSimConnectionMethod]}].", LogSeverity.Info);
            }
            else if (sender.GetType() == typeof(Fsuipc2Cache))
            {

                Fsuipc2Cache c = sender as Fsuipc2Cache;
                switch (FlightSim.FlightSimConnectionMethod)
                {
                    case FlightSimConnectionMethod.FSUIPC:
                        CurrentConnectionMethod = FlightSimConnectionMethod.FSUIPC;
                        FsuipcToolStripMenuItem.Text = i18n._tr("fsuipcStatus") + " (" + FlightSim.FlightSimType.ToString() + ")";
                        break;

                    case FlightSimConnectionMethod.XPLANE:
                    case FlightSimConnectionMethod.XPUIPC:
                        CurrentConnectionMethod = FlightSimConnectionMethod.XPUIPC;
                        FsuipcToolStripMenuItem.Text = "XPUIPC Status";
                        break;

                    case FlightSimConnectionMethod.WIDECLIENT:
                        CurrentConnectionMethod = FlightSimConnectionMethod.WIDECLIENT;
                        FsuipcToolStripMenuItem.Text = "WideClient Status";
                        break;
                }
                FsuipcToolStripMenuItem.Image = Properties.Resources.check;
                FsuipcToolStripMenuItem.Image.Tag = "check";
                FsuipcToolStripMenuItem.Enabled = true;
                AppTelemetry.Instance.TrackFlightSimConnected(FlightSim.FlightSimType.ToString(), c.FlightSimConnectionMethod.ToString());
                Log.Instance.log($"{FlightSim.SimNames[FlightSim.FlightSimType]} detected. [{FlightSim.SimConnectionNames[CurrentConnectionMethod]}].", LogSeverity.Info
                );
            }
            else if (sender is ProSim.ProSimCacheInterface)
            {
                proSimToolStripMenuItem.Text = "ProSim";
                proSimToolStripMenuItem.Image = Properties.Resources.check;
                proSimToolStripMenuItem.Enabled = true;
                Log.Instance.log("Connected to ProSim", LogSeverity.Info);
            }
            else if (sender is Nvan.NvanCacheInterface)
            {
                nvanToolStripMenuItem.Text = "NVAN";
                nvanToolStripMenuItem.Image = Properties.Resources.check;
                nvanToolStripMenuItem.Enabled = true;
                Log.Instance.log("Connected to NVAN", LogSeverity.Info);
            }

            UpdateSeparatorInStatusMenu();
        }

        /// <summary>
        /// gets triggered as soon as the fsuipc is connected
        /// </summary>        
        void CheckAutoRun()
        {
            if (Properties.Settings.Default.AutoRun || cmdLineParams.AutoRun)
            {
                execManager.Stop();
                execManager.Start();
                if (Properties.Settings.Default.MinimizeOnAutoRun)
                {
                    minimizeMainForm(true);
                }
            }
        }

        /// <summary>
        /// shows message to user and stops execution of timer
        /// </summary>
        void SimCache_ConnectionLost(object sender, EventArgs e)
        {
            execManager.Stop();

            if (!execManager.SimAvailable())
            {
                ShowNotification("SimStopped", null, i18n._tr("uiMessageFsHasBeenStopped"));
                UpdateAllConnectionIcons();
                return;
            }

            if (sender.GetType() == typeof(SimConnectCache))
            {
                ShowConnectionLost("SimConnect", i18n._tr("uiMessageSimConnectConnectionLost"));
                UpdateSimConnectStatusIcon();
            }
            else if (sender.GetType() == typeof(XplaneCache))
            {
                ShowConnectionLost("X-Plane", i18n._tr("uiMessageXplaneConnectionLost"));
                UpdateXplaneDirectConnectStatusIcon();
            }
            else if (sender is ProSim.ProSimCacheInterface)
            {
                ShowConnectionLost("ProSim", i18n._tr("uiMessageProSimConnectionLost"));
                UpdateProSimStatusIcon();
            }
            else if (sender is Nvan.NvanCacheInterface)
            {
                ShowConnectionLost("NVAN", i18n._tr("uiMessageNvanConnectionLost"));
                UpdateNvanStatusIcon();
            }
            else
            {
                ShowConnectionLost("FSUIPC", i18n._tr("uiMessageFsuipcConnectionLost"));
                if (execManager.GetSimConnectCache().IsConnected())
                    UpdateFsuipcStatusIcon();
            }

            UpdateSeparatorInStatusMenu();
        }

        /// <summary>
        /// handler which sets the states of UI elements when timer gets started
        /// </summary>
        void ExecManager_Started(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new EventHandler(ExecManager_Started), new object[] { sender, e });
                return;
            }

            updateNotifyContextMenu(execManager.IsStarted());
            UpdateExecutionState();
        } //timer_Started()

        private void UpdateExecutionState()
        {
            MessageExchange.Instance.Publish(new ExecutionState()
            {
                IsRunning = execManager.IsStarted(),
                IsTesting = execManager.TestModeIsStarted(),
                RunAvailable = RunIsAvailable(),
                TestAvailable = TestRunIsAvailable(),
            });
        }

        /// <summary>
        /// handler which sets the states of UI elements when timer gets stopped
        /// </summary>
        void ExecManager_Stopped(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new EventHandler(ExecManager_Stopped), new object[] { sender, e });
                return;
            }

            updateNotifyContextMenu(execManager.IsStarted());

            UpdateExecutionState();
        } //timer_Stopped

        private bool TestRunIsAvailable()
        {
            return execManager.ModulesAvailable() && !execManager.TestModeIsStarted() && !execManager.IsStarted();
        }

        /// <summary>
        /// Timer eventhandler
        /// </summary>        
        void ExecManager_Executed(object sender, EventArgs e)
        {
            toolStripStatusLabel.Text += ".";
            if (toolStripStatusLabel.Text.Length > (10 + i18n._tr("Running").Length))
            {
                toolStripStatusLabel.Text = i18n._tr("Running");
            }
        } //timer_Tick()

        /// <summary>
        /// gathers infos about the connected modules and stores information in different objects
        /// </summary>
        /// <returns>returns true if there are modules present</returns>
        private void UpdateStatusBarModuleInformation()
        {
            modulesToolStripMenuItem.DropDownItems.Clear();

#if ARCAZE
            var modules = execManager.getModuleCache().getModuleInfo();

            foreach (IModuleInfo module in modules)
            {
                modulesToolStripMenuItem.DropDownItems.Add(module.Name + "/ " + module.Serial);
            }
#endif

#if MOBIFLIGHT
            var mfModules = execManager.getMobiFlightModuleCache().GetModuleInfo();

            foreach (IModuleInfo module in mfModules)
            {
                ToolStripDropDownItem item = new ToolStripMenuItem($"{module.Name} ({module.Port})")
                {
                    Tag = module
                };
                item.Click += statusToolStripMenuItemClick;
                modulesToolStripMenuItem.DropDownItems.Add(item);
            }
#endif

            if ((modules.Count() + mfModules.Count()) == 0)
            {
                var item = new ToolStripMenuItem(i18n._tr("uiNone"));
                modulesToolStripMenuItem.DropDownItems.Add(item);
                item.Click += statusToolStripMenuItemClick;

                hasConnectedModules = false;
            }
            else
            {
                hasConnectedModules = true;
            }

            RefreshConnectedDevicesIcon();
        }

        private void statusToolStripMenuItemClick(object sender, EventArgs e)
        {
            MobiFlightModuleInfo moduleInfo = (sender as ToolStripMenuItem).Tag as MobiFlightModuleInfo;

            ShowSettingsDialog("mobiFlightTabPage", moduleInfo, null, null);
        }

        private void peripheralsToolStripMenuItemClick(object sender, EventArgs e)
        {
            ShowSettingsDialog("peripheralsTabPage", null, null, null);
        }

        /// <summary>
        /// updates the context menu entries for start and stop depending
        /// on the current application state
        /// </summary>
        /// <param name="isRunning"></param>
        protected void updateNotifyContextMenu(bool isRunning)
        {
            try
            {
                // The Start entry
                contextMenuStripNotifyIcon.Items[0].Enabled = !isRunning;

                // The Stop entry
                contextMenuStripNotifyIcon.Items[1].Enabled = isRunning;

                if (runningStateBadge == null)
                    runningStateBadge = new RunningStateIconBadge(notifyIcon, this);
                runningStateBadge.Update(isRunning);
            }
            catch (Exception ex)
            {
                // do nothing
                Log.Instance.log(ex.Message, LogSeverity.Info);
            }
        }

        private RunningStateIconBadge runningStateBadge;

        /// <summary>
        /// present errors to user via message dialog or when minimized via balloon
        /// </summary>        
        private void _showError(string msg)
        {
            if (this.WindowState != FormWindowState.Minimized)
            {
                TimeoutMessageDialog.Show(msg, i18n._tr("Hint"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                notifyIcon.ShowBalloonTip(1000, i18n._tr("Hint"), msg, ToolTipIcon.Warning);
            }
        } //_showError()

        /// <summary>
        /// Shows connection lost notification using toast or balloon tip depending on window state
        /// </summary>
        private void ShowConnectionLost(string simType, string fallbackMessage)
        {
            ShowNotification("SimConnectionLost", new Dictionary<string, string>() { { "SimType", simType } }, fallbackMessage);
        } //ShowConnectionLost()

        /// <summary>
        /// Shows a notification using toast or balloon tip depending on window state
        /// </summary>
        private void ShowNotification(string eventName, Dictionary<string, string> context, string fallbackMessage)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                // When minimized, use the existing _showError method which handles balloon notifications
                _showError(fallbackMessage);
                return;
            }

            // Show toast notification when not minimized
            MessageExchange.Instance.Publish(new Notification()
            {
                Event = eventName,
                Context = context
            });
        } //ShowNotification()

        /// <summary>
        /// handles the resize event
        /// </summary>
        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Maximized) return;

            minimizeMainForm(FormWindowState.Minimized == this.WindowState);
        } //MainForm_Resize()

        /// <summary>
        /// handles minimize event
        /// </summary>        
        protected void minimizeMainForm(bool minimized)
        {
            if (minimized)
            {
                notifyIcon.Visible = true;
                notifyIcon.BalloonTipTitle = i18n._tr("uiMessageMFConnectorInterfaceActive");
                notifyIcon.BalloonTipText = i18n._tr("uiMessageApplicationIsRunningInBackgroundMode");
                notifyIcon.ShowBalloonTip(1000);
                this.Hide();
            }
            else
            {
                notifyIcon.Visible = false;
                this.Show();
                if (this.WindowState != FormWindowState.Normal)
                    this.WindowState = FormWindowState.Normal;
                ForceToFront();
                // Hide() destroys the taskbar button, which takes the overlay with it.
                // Re-apply the badge now that Show() has created a fresh button.
                updateNotifyContextMenu(execManager?.IsStarted() ?? false);
            }

            execManager?.OnMinimize(minimized);
        } //minimizeMainForm()

        private void ForceToFront()
        {
            this.BringToFront();

            // this is a hack to make sure that our window is really on top of all others
            // this sequence works in all circumstances.
            this.TopMost = false;
            this.TopMost = true;
            this.TopMost = false;
        }

        /// <summary>
        /// restores the current main form when user clicks on "restore" menu item in notify icon context menu
        /// </summary>
        private void restoreToolStripMenuItem_Click(object sender, EventArgs e)
        {
            minimizeMainForm(false);
        } //wiederherstellenToolStripMenuItem_Click()

        /// <summary>
        /// restores the current main form when user double clicks notify icon
        /// </summary>        
        private void notifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) return;
            minimizeMainForm(false);
        }

        /// <summary>
        /// exits when user selects according menu item in notify icon's context menu
        /// </summary>
        public void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        } //exitToolStripMenuItem_Click()

        /// <summary>
        /// shuts down the application when user selects save changes
        /// </summary>
        public void confirmShutdownSavingChanges()
        {
            saveToolStripButton_Click(this, EventArgs.Empty);

            if (!ProjectHasUnsavedChanges) 
            { 
                Close();
            }
        }

        /// <summary>
        /// shuts down the application when user selects discard changes
        /// </summary>
        public void confirmShutdownDiscardingChanges()
        {
            Close();
        }

        /// <summary>
        /// opens file dialog when clicking on according button
        /// </summary>
        public void loadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog fd = new OpenFileDialog();
            fd.Filter = fileExtensionLoadFilter;

            if (ProjectHasUnsavedChanges && MessageBox.Show(
                       i18n._tr("uiMessageConfirmDiscardUnsaved"),
                       i18n._tr("uiMessageConfirmDiscardUnsavedTitle"),
                       MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                saveToolStripButton_Click(this, new EventArgs());
            }

            if (DialogResult.OK == fd.ShowDialog())
            {
                LoadConfig(fd.FileName);
            }
        }

        private void mergeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenMergeDialog();
        }

        private void OpenMergeDialog()
        {
            // Show a modal dialog after the current event handler is completed, to avoid potential reentrancy caused by running a nested message loop in the WebView2 event handler.
            System.Threading.SynchronizationContext.Current.Post((_) =>
            {
                OpenFileDialog fd = new OpenFileDialog();
                fd.Filter = fileExtensionLoadFilter;

                if (DialogResult.OK == fd.ShowDialog())
                {
                    LoadConfig(fd.FileName, true);
                }
            }, null);
        }

        /// <summary>
        /// Lets the user save a single profile of the current project as a new project file,
        /// e.g. to share it or to merge it into another project.
        /// </summary>
        /// <param name="index">The index of the profile to export.</param>
        private void OpenExportConfigFileDialog(int index)
        {
            // the invalid index is already logged by the ExecutionManager
            if (index < 0 || index >= execManager.Project.ConfigFiles.Count) return;

            var label = execManager.Project.ConfigFiles[index].Label;
            var fileName = string.Join("_", (label ?? string.Empty).Split(Path.GetInvalidFileNameChars()));

            SaveFileDialog fd = new SaveFileDialog
            {
                FileName = fileName,
                Filter = fileExtensionSaveFilter
            };

            if (execManager.Project.FilePath != null)
            {
                fd.InitialDirectory = Path.GetDirectoryName(execManager.Project.FilePath);
            }

            if (DialogResult.OK != fd.ShowDialog()) return;

            try
            {
                execManager.Project.ExportConfigFile(index, fd.FileName);
                Log.Instance.log($"Exported profile \"{label}\" to {fd.FileName}", LogSeverity.Info);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to save: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// gets triggered when user clicks on recent used file entry
        /// loads the according config
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void recentMenuItem_Click(object sender, EventArgs e)
        {
            if (ProjectHasUnsavedChanges && MessageBox.Show(
                       i18n._tr("uiMessageConfirmDiscardUnsaved"),
                       i18n._tr("uiMessageConfirmDiscardUnsavedTitle"),
                       MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                saveToolStripButton_Click(this, new EventArgs());
            }
            LoadConfig((sender as ToolStripMenuItem).Text);
        } //recentMenuItem_Click()

        /// <summary>
        /// Reloads the current project from its file on disk, discarding in-memory changes.
        /// The frontend confirms with the user before requesting this when there are unsaved changes.
        /// </summary>
        public void ReloadProjectFromDisk()
        {
            var filePath = execManager.Project?.FilePath;
            if (string.IsNullOrEmpty(filePath))
            {
                Log.Instance.log("Reload requested but the current project has not been saved to a file yet.", LogSeverity.Warn);
                return;
            }

            Log.Instance.log($"Reloading project from disk: {filePath}", LogSeverity.Info);
            LoadConfig(filePath);
        }

        /// <summary>
        /// loads the according config given by filename
        /// </summary>        
        public void LoadConfig(string fileName, bool merge = false)
        {
            if (!System.IO.File.Exists(fileName))
            {
                MessageBox.Show(i18n._tr("uiMessageConfigNotFound"), i18n._tr("Hint"));
                return;
            }

            if (fileName.IndexOf(".aic") != -1)
            {
                if (MessageBox.Show(i18n._tr("uiMessageMigrateConfigFileYesNo"), i18n._tr("Hint"), MessageBoxButtons.OKCancel) == System.Windows.Forms.DialogResult.Cancel)
                {
                    return;
                }

                SaveFileDialog fd = new SaveFileDialog
                {
                    FileName = fileName.Replace(".aic", ".mcc"),
                    Filter = "MobiFlight Connector Config (*.mcc)|*.mcc"
                };
                if (DialogResult.OK != fd.ShowDialog())
                {
                    return;
                }

                String file = System.IO.File.ReadAllText(fileName);
                String newFile = file.Replace("ArcazeFsuipcConnector", "MFConnector");
                System.IO.File.WriteAllText(fd.FileName, newFile);
                fileName = fd.FileName;
            }
            else
            {
                String file = System.IO.File.ReadAllText(fileName);
                if (file.IndexOf("ArcazeUSB.ArcazeConfigItem") != -1)
                {
                    SaveFileDialog fd = new SaveFileDialog
                    {
                        FileName = fileName.Replace(".mcc", "_v6.0.mcc")
                    };

                    if (MessageBox.Show(i18n._tr("uiMessageMigrateConfigFileV60YesNo"), i18n._tr("Hint"), MessageBoxButtons.YesNo) == System.Windows.Forms.DialogResult.Yes)
                    {
                        fd.Filter = "MobiFlight Connector Config (*.mcc)|*.mcc";
                        if (DialogResult.OK != fd.ShowDialog())
                        {
                            return;
                        }
                    }

                    String newFile = file.Replace("ArcazeUSB.ArcazeConfigItem", "MobiFlight.OutputConfigItem");
                    System.IO.File.WriteAllText(fd.FileName, newFile);
                    fileName = fd.FileName;
                }
            }

            execManager.Stop();

            bool mergeRecorded = false;

            try
            {
                if (!merge)
                {
                    var newProject = new Project() { FilePath = fileName };
                    newProject.OpenFile();
                    newProject.DetermineProjectInfos();
                    execManager.Project = newProject;
                }
                else
                {
                    var additionalProject = new Project
                    {
                        FilePath = fileName
                    };

                    additionalProject.OpenFile();

                    var mergedFiles = additionalProject.ConfigFiles.ToList();

                    if (mergedFiles.Count == 0)
                    {
                        return;
                    }

                    execManager.RecordProfileMerged(mergedFiles);
                    mergeRecorded = true;
                    execManager.Project.ConfigFiles =
                        new ObservableCollection<ConfigFile>(
                            execManager.Project.ConfigFiles.Concat(mergedFiles)
                        );
                }

                ControllerBindingService.PerformAutoBinding(execManager.Project);

                execManager.Project.ConfigFiles.ToList().ForEach(configFile =>
                {
                    if (!configFile.HasDuplicateGuids()) return;
                    Log.Instance.log($"{configFile.FileName} has duplicate GUIDs and will be fixed.", LogSeverity.Warn);
                    configFile.RemoveDuplicateGuids();
                    if (!merge) ProjectOrConfigFileHasChanged();
                });
                mergeRecorded = false;
            }
            catch (InvalidExpressionException)
            {
                if (mergeRecorded)
                {
                    execManager.CancelLastProfileMerge();
                }
                // no inputs configured... old format... just ignore
            }
            catch (Exception ex)
            {
                if (mergeRecorded)
                {
                    execManager.CancelLastProfileMerge();
                }
                // show that something went wrong opening the file.
                MessageExchange.Instance.Publish(new Notification()
                {
                    Event = "ProjectFileLoadError",
                    Context = new Dictionary<string, string>()
                    {
                        { "FileName", fileName },
                        { "ErrorMessage", ex.Message  }
                    }
                });

                return;
            }

            if (!merge)
            {
                // the original file name has to be stored
                // in the list of recent files.
                ProjectListManager.OpenProject(execManager.Project.ToProjectInfo());

                // set the button back to "disabled"
                // since due to initiliazing the dataSet
                // it will automatically gets enabled
                ResetProjectAndConfigChanges();
            }

            // Track config loaded event
            AppTelemetry.Instance.ProjectLoaded(execManager.Project);
            AppTelemetry.Instance.TrackBoardStatistics(execManager);
            AppTelemetry.Instance.TrackSettings();

            ProjectLoaded?.Invoke(this, execManager.Project);
        }

        private void ResetProjectAndConfigChanges()
        {
            _projectChangeRevision++;

            _listSeriesRevision = -1;
            _listSeriesRemaining = 0;

            execManager?.ClearConfigListUndoHistory();

            ProjectHasUnsavedChanges = false;
            SetProjectFilePathInTitle();
        }

        private void SetTitle(string title)
        {
            string NewTitle = $"MobiFlight Connector - {DisplayVersion()}";
            var saveStatus = ProjectHasUnsavedChanges ? "*" : string.Empty;

            if (ProjectHasUnsavedChanges || !string.IsNullOrEmpty(title))
            {
                NewTitle = $"{title}{saveStatus} - {NewTitle}";
            }

            Text = NewTitle;
        }

        public static String DisplayVersion()
        {
            if (VersionBeta.Split('.')[3] != "0")
            {
                return VersionBeta + " (BETA)";
            }

            return Version;
        }

        public static String CurrentVersion()
        {
            if (VersionBeta.Split('.')[3] != "0")
                return VersionBeta;

            return Version;
        }

        private void SetProjectFilePathInTitle()
        {
            SetTitle(execManager.Project?.FilePath ?? string.Empty);
        }

        /// <summary>
        /// saves the current config to filename
        /// </summary>        
        private void SaveConfig(string fileName)
        {
            execManager.Project.FilePath = fileName;
            // Issue 1401: Saving the file can result in an UnauthorizedAccessException, so catch any
            // errors during save and show it in a dialog instead of crashing.
            try
            {
                execManager.Project.SaveFile();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to save: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MessageExchange.Instance.Publish(new ProjectStatus()
                {
                    HasChanged = ProjectHasUnsavedChanges,
                    SaveStatus = "error"
                });
                return;
            }

            ProjectListManager.OpenProject(execManager.Project.ToProjectInfo());

            MessageExchange.Instance.Publish(execManager.Project);
            ResetProjectAndConfigChanges();

            MessageExchange.Instance.Publish(new ProjectStatus()
            {
                HasChanged = ProjectHasUnsavedChanges,
                SaveStatus = "success"
            });
        }

        private void UpdateSimConnectStatusIcon()
        {
            simConnectToolStripMenuItem.Image = Properties.Resources.warning;
            simConnectToolStripMenuItem.Visible = true;
            simConnectToolStripMenuItem.Enabled = true;
            simConnectToolStripMenuItem.ToolTipText = "Some configs are using MSFS2020 presets -> WASM module required";

            if (!execManager.Project.ContainsConfigOfSourceType(new SimConnectSource()))
            {
                simConnectToolStripMenuItem.Image = Properties.Resources.disabled;
                simConnectToolStripMenuItem.Visible = false;
                simConnectToolStripMenuItem.Enabled = false;
                UpdateSeparatorInStatusMenu();
                return;
            }

            if (execManager.GetSimConnectCache().IsConnected())
                simConnectToolStripMenuItem.Image = Properties.Resources.check;
            else
                SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.warning;

            UpdateSeparatorInStatusMenu();
        }

        private void UpdateSeparatorInStatusMenu()
        {
            separatorToolStripMenuItem.Visible = simConnectToolStripMenuItem.Enabled || xPlaneDirectToolStripMenuItem.Enabled || FsuipcToolStripMenuItem.Enabled || proSimToolStripMenuItem.Enabled || nvanToolStripMenuItem.Enabled;
        }

        private void UpdateXplaneDirectConnectStatusIcon()
        {
            xPlaneDirectToolStripMenuItem.Image = Properties.Resources.warning;
            xPlaneDirectToolStripMenuItem.Visible = true;
            xPlaneDirectToolStripMenuItem.Enabled = true;
            xPlaneDirectToolStripMenuItem.ToolTipText = "Some configs are using XPlane DataRefs/Commands -> XPlane direct required";

            if (!execManager.Project.ContainsConfigOfSourceType(new XplaneSource()))
            {
                xPlaneDirectToolStripMenuItem.Image = Properties.Resources.disabled;
                xPlaneDirectToolStripMenuItem.Visible = false;
                xPlaneDirectToolStripMenuItem.Enabled = false;
                UpdateSeparatorInStatusMenu();
                return;
            }

            if (execManager.GetXPlaneConnectCache().IsConnected())
                xPlaneDirectToolStripMenuItem.Image = Properties.Resources.check;
            else
                SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.warning;

            UpdateSeparatorInStatusMenu();
        }

        private void UpdateFsuipcStatusIcon()
        {
            FsuipcToolStripMenuItem.Image = Properties.Resources.warning;
            FsuipcToolStripMenuItem.Visible = true;
            FsuipcToolStripMenuItem.Enabled = true;
            FsuipcToolStripMenuItem.ToolTipText = "Some configs are using FSUIPC -> FSUIPC required";

            if (!execManager.Project.ContainsConfigOfSourceType(new FsuipcSource()))
            {
                FsuipcToolStripMenuItem.Image = Properties.Resources.disabled;
                FsuipcToolStripMenuItem.Visible = false;
                FsuipcToolStripMenuItem.Enabled = false;
                UpdateSeparatorInStatusMenu();
                return;
            }

            if (execManager.GetFsuipcConnectCache().IsConnected())
                FsuipcToolStripMenuItem.Image = Properties.Resources.check;
            else
                SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.warning;

            UpdateSeparatorInStatusMenu();
        }

        private void UpdateProSimStatusIcon()
        {
            proSimToolStripMenuItem.Image = Properties.Resources.warning;
            proSimToolStripMenuItem.Visible = true;
            proSimToolStripMenuItem.Enabled = true;

            if (execManager.GetProSimCache().IsConnected())
            {
                proSimToolStripMenuItem.Image = Properties.Resources.check;
            }

            UpdateSeparatorInStatusMenu();
        }

        private void UpdateNvanStatusIcon()
        {
            nvanToolStripMenuItem.Image = Properties.Resources.warning;
            nvanToolStripMenuItem.Visible = true;
            nvanToolStripMenuItem.Enabled = true;

            if (execManager.GetNvanCache().IsConnected())
            {
                nvanToolStripMenuItem.Image = Properties.Resources.check;
            }

            UpdateSeparatorInStatusMenu();
        }

        private void UpdateSimStatusIcon()
        {
            if (execManager.SimConnected())
            {
                SimConnectionIconStatusToolStripStatusLabel.Image = Properties.Resources.check;
            }
        }

        /// <summary>
        /// resets the config after presenting a message box where user hast to confirm the reset first
        /// </summary>
        public void newFileToolStripMenuItem_Click(CommandMainMenuOptions options)
        {
            if (ProjectHasUnsavedChanges && MessageBox.Show(
                       i18n._tr("uiMessageConfirmNewConfig"),
                       i18n._tr("uiMessageConfirmNewConfigTitle"),
                       MessageBoxButtons.OKCancel) == DialogResult.Cancel)
            {
                return;
            }

            CreateNewProject(options.Project);
        } //toolStripMenuItem3_Click()

        public void CreateNewProject(Project project)
        {
            project.ConfigFiles.Add(CreateDefaultConfigFile());
            execManager.Project = project;

            // Indicate that the new project has unsaved changes
            // because it was never saved before.
            ProjectHasUnsavedChanges = true;
            SetProjectFilePathInTitle();
        }

        public void AddNewFileToProject(string label)
        {
            execManager.Stop();

            ConfigFile newConfigFile = CreateDefaultConfigFile();

            if (!string.IsNullOrEmpty(label))
            {
                newConfigFile.Label = label;
            }

            int newIndex = execManager.Project.ConfigFiles.Count;

            execManager.RecordProfileAdded(
                newConfigFile,
                newIndex
            );

            execManager.Project.ConfigFiles.Add(newConfigFile);

            ProjectLoaded?.Invoke(this, execManager.Project);
        }

        private static ConfigFile CreateDefaultConfigFile()
        {
            return new ConfigFile()
            {
                Label = "New file",
                EmbedContent = true
            };
        }

        /// <summary>
        /// gets triggered if user uses clicks save button from toolbar
        /// </summary>
        public void saveToolStripButton_Click(object sender, EventArgs e)
        {
            var currentProject = execManager.Project;

            // if no filename is known yet
            // trigger save as dialog
            if (currentProject.FilePath == null)
            {
                saveAsToolStripMenuItem_Click(sender, e);
                return;
            }

            // if the file extension is outdated
            if (!currentProject.FilePath.EndsWith(Project.FileExtension))
            {
                // migrate the file extension
                var newFilePath = currentProject.MigrateFileExtension();

                // we can't just save
                // if there is a file with that name already
                if (File.Exists(newFilePath))
                {

                    // in that case show the "save as"-dialog
                    saveAsToolStripMenuItem_Click(sender, e);
                    return;
                }

                // if no conflict, we can show a notification 
                // to the user to let them know we saved it with a new name
                MessageExchange.Instance.Publish(new Notification()
                {
                    Event = "ProjectFileExtensionMigrated"
                });
            }

            // if the file extension is ok, just save
            // without any notifications or user interactions
            SaveConfig(execManager.Project.FilePath);
        } //saveToolStripButton_Click()

        /// <summary>
        /// triggers the save dialog if user clicks on according buttons
        /// </summary>
        public void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFileDialog fd = new SaveFileDialog();
            fd.FileName = execManager.Project.Name;

            if (execManager.Project.FilePath != null)
            {
                fd.InitialDirectory = Path.GetDirectoryName(execManager.Project.FilePath);
                fd.FileName = Path.GetFileNameWithoutExtension(execManager.Project.FilePath);
            }

            fd.Filter = fileExtensionSaveFilter;
            if (DialogResult.OK == fd.ShowDialog())
            {
                SaveConfig(fd.FileName);
                return;
            }

            MessageExchange.Instance.Publish(new ProjectStatus()
            {
                HasChanged = ProjectHasUnsavedChanges,
                SaveStatus = "cancelled"
            });
        } //saveToolStripMenuItem_Click()

        private void TaskBar_StartProjectExecution(object sender, EventArgs e)
        {
            StartProjectExecution();
        }

        private void TaskBar_StopExecution(object sender, EventArgs e)
        {
            StopExecution();
        }

        /// <summary>
        /// toggles the current timer when user clicks on respective run/stop buttons
        /// </summary>
        public void StartProjectExecution()
        {
            if (execManager.IsStarted()) return;

            execManager.Start();
        } //buttonToggleStart_Click()

        public void StartTestModeExecution()
        {
            execManager.TestModeStart();
        }

        public void StopExecution()
        {
            execManager.Stop();
            execManager.TestModeStop();
        }

        public void ToggleAutoRunSetting()
        {
            setAutoRunValue(!Properties.Settings.Default.AutoRun);
        }

        public void RenameProject(string newName)
        {
            if (string.IsNullOrEmpty(newName)) return;
            execManager.Project.Name = newName;
        }

        private void setAutoRunValue(bool value)
        {
            Properties.Settings.Default.AutoRun = value;

            // Triggers update to frontend
            Properties.Settings.Default.Save();
        }

        public void settingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ShowSettingsDialog("GeneralTabPage", null, null, null) == System.Windows.Forms.DialogResult.OK)
            {
#if ARCAZE
                execManager.updateModuleSettings(execManager.getModuleCache().GetArcazeModuleSettings());
#endif
            }
        }

        public void ShowControllersSettingsDialog()
        {
            ShowSettingsDialog("mobiFlightTabPage", null, null, null);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Closing the form before the execManager
            // means there is nothing we could ever save, so we just return here.
            if (execManager == null) return;
            
            var shouldConfirmShutdown =
                e.CloseReason == CloseReason.UserClosing &&
                ProjectHasUnsavedChanges &&
                !commandShutdownHandler.IsShutdownConfirmed;

            if (shouldConfirmShutdown)
            {
                e.Cancel = true;
                MessageExchange.Instance.Publish(new ShutdownConfirmationRequested());
                return;
            }

            execManager.Stop();
        }

        public void documentationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl(i18n._tr("WebsiteUrlHelp"));
        }

        public void donateToolStripButton_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl("https://www.paypal.com/cgi-bin/webscr?cmd=_s-xclick&hosted_button_id=7GV3DCC7BXWLY");
        }

        /// <summary>
        /// Increases the zoom level of the WebView2 frontend by 10%
        /// </summary>
        public void ZoomIn()
        {
            double currentZoom = frontendPanel1.GetZoomFactor();
            if (currentZoom > 0.0)
            {
                double newZoom = currentZoom + ZOOM_INCREMENT;
                frontendPanel1.SetZoomFactor(newZoom);
            }
        }

        /// <summary>
        /// Decreases the zoom level of the WebView2 frontend by 10%
        /// </summary>
        public void ZoomOut()
        {
            double currentZoom = frontendPanel1.GetZoomFactor();
            if (currentZoom > 0.0)
            {
                double newZoom = Math.Max(currentZoom - ZOOM_INCREMENT, ZOOM_MINIMUM);
                frontendPanel1.SetZoomFactor(newZoom);
            }
        }

        /// <summary>
        /// Resets the zoom level of the WebView2 frontend to 100%
        /// </summary>
        public void ZoomReset()
        {
            frontendPanel1.SetZoomFactor(1.0);
        }

        private void MainForm_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S)       // Ctrl-S Save
            {
                // Do what you want here
                e.SuppressKeyPress = true;  // Stops bing! Also sets handled which stop event bubbling
                if (ProjectHasUnsavedChanges)
                    saveToolStripButton_Click(null, null);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_SHOWME)
            {
                ShowMe();
            }
            if (m.Msg == SimConnectMSFS.SimConnectCache.WM_USER_SIMCONNECT) execManager?.HandleWndProc(ref m);

            base.WndProc(ref m);
        }

        private void ShowMe()
        {
            minimizeMainForm(false);
        }

        public void installWasmModuleToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InstallWasmModule();
        }

        private void InstallWasmModule()
        {
            WasmModuleUpdater updater = new WasmModuleUpdater();
            bool Is2020Different = false;
            bool Is2024Different = false;
            bool Update2020Successful = false;
            bool Update2024Successful = false;

            try
            {

                if (!updater.AutoDetectCommunityFolder())
                {
                    TimeoutMessageDialog.Show(
                       i18n._tr("uiMessageWasmUpdateCommunityFolderNotFound"),
                       i18n._tr("uiMessageWasmUpdater"),
                       MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Is2020Different = updater.WasmModulesAreDifferent(updater.CommunityFolder);
                Is2024Different = updater.WasmModulesAreDifferent(updater.CommunityFolder2024);

                // If neither are different then just tell the user and return, doing nothing.
                if (!Is2020Different && !Is2024Different)
                {
                    TimeoutMessageDialog.Show(
                       i18n._tr("uiMessageWasmUpdateAlreadyInstalled"),
                       i18n._tr("uiMessageWasmUpdater"),
                       MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Issue 1872: If the sim is running warn the user then bail
                if (IsMSFSRunning)
                {
                    MessageBox.Show(
                       i18n._tr("uiMessageWasmMSFSRunning"),
                       i18n._tr("uiMessageWasmUpdater"),
                       MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (Is2020Different)
                {
                    Update2020Successful = HandleWasmInstall(updater, updater.CommunityFolder, "2020");
                }
                else
                {
                    Log.Instance.log($"WASM module for MSFS2020 is already up-to-date.", LogSeverity.Info);
                }

                if (Is2024Different)
                {
                    Update2024Successful = HandleWasmInstall(updater, updater.CommunityFolder2024, "2024");
                }
                else
                {
                    Log.Instance.log($"WASM module for MSFS2024 is already up-to-date.", LogSeverity.Info);
                }

                // If either update is successful then show the success dialog.
                if (Update2020Successful || Update2024Successful)
                {
                    TimeoutMessageDialog.Show(
                       i18n._tr("uiMessageWasmUpdateInstallationSuccessful"),
                       i18n._tr("uiMessageWasmUpdater"),
                       MessageBoxButtons.OK, MessageBoxIcon.Information);

                    return;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.log(ex.Message, LogSeverity.Error);
            }

            // We only get here in case of an error.
            TimeoutMessageDialog.Show(
                i18n._tr("uiMessageWasmUpdateInstallationError"),
                i18n._tr("uiMessageWasmUpdater"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>
        /// Handles all the necessary and log messages for installing the WASM with different versions of MSFS.
        /// </summary>
        /// <param name="updater">The WASM updater to use</param>
        /// <param name="communityFolder">The path to the community folder</param>
        /// <param name="msfsVersion">The version of MSFS, either "2020" or "2024"</param>
        /// <returns></returns>
        private static bool HandleWasmInstall(WasmModuleUpdater updater, string communityFolder, string msfsVersion)
        {
            if (String.IsNullOrEmpty(communityFolder))
            {
                Log.Instance.log($"Skipping WASM install for MSFS{msfsVersion} since no community folder was found. This likely means MSFS{msfsVersion} is not installed.", LogSeverity.Info);
                return true;
            }

            bool result = updater.InstallWasmModule(communityFolder);

            if (result)
            {
                Log.Instance.log($"Successfully installed WASM module for MSFS{msfsVersion}.", LogSeverity.Info);
            }

            return result;
        }

        private void downloadLatestEventsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WasmModuleUpdater updater = new WasmModuleUpdater();
            ProgressForm progressForm = new ProgressForm();
            Control MainForm = this;

            updater.DownloadAndInstallProgress += progressForm.OnProgressUpdated;
            Task.Run(async () =>
            {
                if (!updater.AutoDetectCommunityFolder())
                {
                    Log.Instance.log(i18n._tr("uiMessageWasmUpdateCommunityFolderNotFound"), LogSeverity.Error);
                    return;
                }

                if (await updater.InstallWasmEvents())
                {
                    progressForm.DialogResult = DialogResult.OK;
                }
                else
                {
                    progressForm.DialogResult = DialogResult.No;
                    Log.Instance.log(i18n._tr("uiMessageWasmEventsInstallationError"), LogSeverity.Error);
                }
            }
            );

            if (progressForm.ShowDialog() == DialogResult.OK)
            {
                TimeoutMessageDialog.Show(
                   i18n._tr("uiMessageWasmEventsInstallationSuccessful"),
                   i18n._tr("uiMessageWasmUpdater"),
                   MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                TimeoutMessageDialog.Show(
                    i18n._tr("uiMessageWasmEventsInstallationError"),
                    i18n._tr("uiMessageWasmUpdater"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            progressForm.Dispose();
        }

        private void DownloadHubHopPresets()
        {
            WasmModuleUpdater updater = new WasmModuleUpdater();

            // Reset the update progress
            // also required for the UI to show a new notification.
            HubHopState.UpdateProgress = 0;

            updater.DownloadAndInstallProgress += (s, e) =>
            {
                HubHopState.Result = "InProgress";
                HubHopState.UpdateProgress = e.Current;
            };

            Task.Run(async () =>
            {
                if (await updater.DownloadHubHopPresets())
                {
                    HubHopState.Result = "Success";

                    var lastModification = WasmModuleUpdater.HubHopPresetTimestamp();
                    HubHopState.LastUpdate = lastModification;
                    UpdateHubHopTimestampInStatusBar(lastModification);
                }
                else
                {
                    Log.Instance.log(i18n._tr("uiMessageHubHopUpdateError"), LogSeverity.Error);
                    HubHopState.Result = "Error";
                }
            });
        }

        public void downloadHubHopPresetsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DownloadHubHopPresets();
        }

        private void UpdateHubHopTimestampInStatusBar(DateTime lastModification)
        {
            toolStripStatusLabelHubHop.Text = lastModification.ToLocalTime().ToShortDateString();
            toolStripStatusLabelHubHop.ToolTipText = lastModification.ToLocalTime().ToString();
        }

        public void openDiscordServer_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl("https://discord.gg/U28QeEJpBV");
        }

        private void StatusBarToolStripButton_Click(object sender, EventArgs e)
        {
            ShowSettingsDialog("mobiFlightTabPage", null, null, null);
        }

        public void YouTubeToolStripButton_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl("https://www.youtube.com/channel/UCxsoCWDKRyu3MpQKNZEXUYA");
        }

        public void HubHopToolStripButton_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl("https://hubhop.mobiflight.com/");
        }

        public void releaseNotesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ProcessHelpers.OpenUrl($"https://github.com/MobiFlight/MobiFlight-Connector/releases/tag/{CurrentVersion()}");
        }

        public static bool ContainsConfigOfSourceType(List<IConfigItem> configItems, Source type)
        {
            var result = false;
            if (type is SimConnectSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is SimConnectSource) ||
                        configItems
                        .Any(x => x is InputConfigItem && (x as InputConfigItem)?.GetInputActionsByType(typeof(MSFS2020CustomInputAction)).Count > 0);
            }
            else if (type is FsuipcSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is FsuipcSource) ||
                         configItems
                        .Any(x => x is InputConfigItem &&
                                  (
                                  (x as InputConfigItem)?.GetInputActionsByType(typeof(FsuipcOffsetInputAction)).Count > 0 ||
                                  (x as InputConfigItem)?.GetInputActionsByType(typeof(EventIdInputAction)).Count > 0 ||
                                  (x as InputConfigItem)?.GetInputActionsByType(typeof(PmdgEventIdInputAction)).Count > 0 ||
                                  (x as InputConfigItem)?.GetInputActionsByType(typeof(JeehellInputAction)).Count > 0 ||
                                  (x as InputConfigItem)?.GetInputActionsByType(typeof(LuaMacroInputAction)).Count > 0
                                  )
                                  );
            }
            else if (type is XplaneSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is XplaneSource) ||
                         configItems
                        .Any(x => x is InputConfigItem && (x as InputConfigItem)?.GetInputActionsByType(typeof(XplaneInputAction)).Count > 0);
            }
            else if (type is VariableSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is VariableSource) ||
                         configItems
                        .Any(x => x is InputConfigItem && (x as InputConfigItem)?.GetInputActionsByType(typeof(VariableInputAction)).Count > 0);
            }
            else if (type is ProSimSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is ProSimSource) ||
                         configItems
                        .Any(x => x is InputConfigItem && (x as InputConfigItem)?.GetInputActionsByType(typeof(ProSimInputAction)).Count > 0);
            }
            else if (type is NvanSource)
            {
                result = configItems
                        .Any(x => x is OutputConfigItem && (x as OutputConfigItem)?.Source is NvanSource) ||
                         configItems
                        .Any(x => x is InputConfigItem && (x as InputConfigItem)?.GetInputActionsByType(typeof(NvanInputAction)).Count > 0);
            }
            return result;
        }

        private void RestoreAutoLoadConfig()
        {
            AutoLoadConfigs = JsonConvert.DeserializeObject<Dictionary<string, string>>(Properties.Settings.Default.AutoLoadLinkedConfigList);
            if (AutoLoadConfigs == null)
                AutoLoadConfigs = new Dictionary<string, string>();
            ;
        }

        private void SaveAutoLoadConfig()
        {
            Properties.Settings.Default.AutoLoadLinkedConfigList = JsonConvert.SerializeObject(AutoLoadConfigs);
            Properties.Settings.Default.Save();
            UpdateAutoLoadMenu();
        }

        private void UpdateAutoLoadConfig()
        {
            autoloadToggleToolStripMenuItem.Checked = Properties.Settings.Default.AutoLoadLinkedConfig;
        }

        private void autoloadToggleToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.AutoLoadLinkedConfig = !Properties.Settings.Default.AutoLoadLinkedConfig;
            UpdateAutoLoadConfig();
        }

        private void linkCurrentConfigToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var aircraftName = toolStripAircraftDropDownButton.Text ?? string.Empty;
            var key = $"{FlightSim.FlightSimType}:{aircraftName}";

            AutoLoadConfigs[key] = execManager.Project.FilePath;

            SaveAutoLoadConfig();
        }

        private void unlinkConfigToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var aircraftName = toolStripAircraftDropDownButton.Text ?? string.Empty;
            var key = $"{FlightSim.FlightSimType}:{aircraftName}";
            toolStripAircraftDropDownButton.Image = null;

            if (!AutoLoadConfigs.Remove(key)) return;

            SaveAutoLoadConfig();
        }

        protected void UpdateAutoLoadMenu()
        {
            var aircraftName = toolStripAircraftDropDownButton.Text;
            var key = $"{FlightSim.FlightSimType}:{aircraftName}";

            ResetAutoLoadMenu();

            if (!AutoLoadConfigs.ContainsKey(key)) return;
            var linkedFile = AutoLoadConfigs[key];

            UpdateAutoLoadMenuWithLinkedFile(linkedFile);
        }

        private void UpdateAutoLoadMenuWithLinkedFile(string linkedFile)
        {

            if (string.IsNullOrEmpty(linkedFile)) return;

            toolStripAircraftDropDownButton.Image = Properties.Resources.warning;
            linkCurrentConfigToolStripMenuItem.Enabled = (execManager?.Project?.FilePath != null);
            removeLinkConfigToolStripMenuItem.Enabled = true;
            openLinkedConfigToolStripMenuItem.Enabled = true;
            openLinkFilenameToolStripMenuItem.Text = linkedFile;

            if (linkedFile != execManager?.Project?.FilePath) return;

            linkCurrentConfigToolStripMenuItem.Enabled = false;
            openLinkedConfigToolStripMenuItem.Enabled = false;
            toolStripAircraftDropDownButton.Image = Properties.Resources.check;
        }

        private void ResetAutoLoadMenu()
        {
            toolStripAircraftDropDownButton.Image = null;
            linkCurrentConfigToolStripMenuItem.Enabled = (execManager?.Project?.FilePath != null);
            removeLinkConfigToolStripMenuItem.Enabled = false;
            openLinkedConfigToolStripMenuItem.Enabled = false;
            openLinkFilenameToolStripMenuItem.Text = "";
        }

        private void openLinkedConfigToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var aircraftName = toolStripAircraftDropDownButton.Text;
            var key = $"{FlightSim.FlightSimType}:{aircraftName}";
            if (!AutoLoadConfigs.ContainsKey(key)) return;

            var linkedFile = AutoLoadConfigs[key];

            if (ProjectHasUnsavedChanges && MessageBox.Show(
                       i18n._tr("uiMessageConfirmDiscardUnsaved"),
                       i18n._tr("uiMessageConfirmDiscardUnsavedTitle"),
                       MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                saveToolStripButton_Click(this, new EventArgs());
            }

            LoadConfig(linkedFile);
        }

        public void copyLogsToClipboardToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                logAppenderFile.CopyToClipboard();
            }
            catch (FileLoadException ex)
            {
                MessageBox.Show("No logs available to copy. Make sure logging is enabled in settings then try again.", "Copy to clipboard");
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to copy logs to the clipboard: {ex.Message}", "Copy to clipboard");
                return;
            }

            MessageBox.Show("Logs successfully copied to the clipboard.", "Copy to clipboard");
        }

        internal void updateProjectSettings(Project project)
        {
            execManager.Project.Name = project.Name;
            execManager.Project.Sim = project.Sim;
            execManager.Project.Features = project.Features;
            execManager.Project.Aircraft = project.Aircraft;
            saveToolStripButton_Click(null, null);
        }

        internal void RecentFilesRemove(int index)
        {
            ProjectListManager.RemoveProjectByIndex(index);
        }

        internal void ToggleLog()
        {
            Properties.Settings.Default.LogEnabled = !Properties.Settings.Default.LogEnabled;
            Properties.Settings.Default.Save();
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    internal static class Helper
    {
        public static void DoubleBufferedDGV(this DataGridView dgv, bool setting)
        {
            Type dgvType = dgv.GetType();
            PropertyInfo pi = dgvType.GetProperty("DoubleBuffered",
                  BindingFlags.Instance | BindingFlags.NonPublic);
            pi.SetValue(dgv, setting, null);
        }
    }

    // this class just wraps some Win32 stuff that we're going to use
    internal class NativeMethods
    {
        public const int HWND_BROADCAST = 0xffff;
        public static readonly int WM_SHOWME = RegisterWindowMessage("WM_SHOWME");
        [DllImport("user32")]
        public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam);
        [DllImport("user32")]
        public static extern int RegisterWindowMessage(string message);
    }
}