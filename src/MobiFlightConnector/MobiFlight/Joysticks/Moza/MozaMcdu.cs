using MobiFlight.Joysticks.Cdu;
using MobiFlightMoza;
using MobiFlightWwFcu;
using System;

namespace MobiFlight.Joysticks.Moza
{
    /// <summary>
    /// The MOZA FCD Display's display module, on top of the base unit's buttons/LEDs.
    /// Registers with the shared <see cref="ICduWebsocketHub"/> once the device's own
    /// <c>cabinPosition</c> setting resolves which seat path it drives - not eagerly at
    /// <see cref="Connect"/> time, since the seat isn't known yet.
    /// </summary>
    internal class MozaMcdu : MozaBaseController, ICduDataConsumer
    {
        /// <summary>The address a MobiFlight config "LCD Display" binding uses to target the MCDU screen.</summary>
        private const string ScreenAddress = "Mcdu Screen";

        public override string Name => Definition?.InstanceName ?? "MOZA MA3F MFCD Display";

        private static readonly TimeSpan ScreenConnectRetryInterval = TimeSpan.FromSeconds(2);
        // Matches McduInitConfig's TcpKeyframeIntervalMs (750) - that field is what we tell
        // the device our own resync cadence will be, so the actual resend interval has to
        // honor it, not just be close to it.
        private static readonly TimeSpan ScreenRefreshInterval = TimeSpan.FromMilliseconds(750);

        private readonly IMozaScreenControl ScreenControl;
        private readonly ICduWebsocketHub Hub;
        private string RegisteredPath;
        private bool ScreenConnected;
        private DateTime NextScreenConnectAttempt = DateTime.MinValue;
        private string LastSubmittedJson;
        private DateTime NextScreenRefresh = DateTime.MaxValue;

        public MozaMcdu(string serial, JoystickDefinition definition, ICduWebsocketHub hub)
            : this(serial, definition, hub, new MozaScreenControl(definition.ProductId, serial))
        {
        }

        // Testing seam: lets tests substitute a fake IMozaScreenControl.
        internal MozaMcdu(string serial, JoystickDefinition definition, ICduWebsocketHub hub, IMozaScreenControl screenControl)
            : base(serial, definition)
        {
            Hub = hub;
            ScreenControl = screenControl;
            ScreenControl.CabinPositionResolved += OnCabinPositionResolved;
            ScreenControl.ErrorMessageCreated += message => Log.Instance.log(message, LogSeverity.Error);
            ScreenControl.TraceCreated += message => Log.Instance.log(message, LogSeverity.Debug);
        }

        public override void Connect(IntPtr handle)
        {
            base.Connect(handle);
            TryConnectScreen();
        }

        public override void Update()
        {
            base.Update();
            if (!ScreenConnected)
            {
                TryConnectScreen();
                return;
            }
            if (LastSubmittedJson != null && DateTime.Now >= NextScreenRefresh)
            {
                // ForceResend, not SubmitScreenData - resubmitting identical JSON would just
                // get silently deduped by McduFrameBuilder's own unchanged-page check and
                // never actually touch the wire.
                ScreenControl.ForceResend();
                NextScreenRefresh = DateTime.Now + ScreenRefreshInterval;
            }
        }

        // The CDC display interface can still be mid-enumeration by Windows when the base
        // unit's HID interface is already usable (e.g. right after a power cycle), so a
        // single attempt at Connect() time isn't reliable - retried here, throttled so a
        // missing device doesn't repeat the WMI port lookup on every 20ms poll tick.
        private void TryConnectScreen()
        {
            if (ScreenConnected || DateTime.Now < NextScreenConnectAttempt) return;

            if (ScreenControl.Connect())
            {
                ScreenConnected = true;
                SubmitScreenData(WinCtrlConstants.InitialDisplayJson);
                // Resync whatever LED state was already set (e.g. via SetOutputDeviceState
                // before the screen connected) - SetLed() before this point is silently
                // dropped since the panel-command session isn't up yet.
                PushLedStates();
            }
            else
            {
                Log.Instance.log($"{Name} - CDC display port not found yet, will retry.", LogSeverity.Debug);
                NextScreenConnectAttempt = DateTime.Now + ScreenConnectRetryInterval;
            }
        }

        private void OnCabinPositionResolved(byte cabinPosition)
        {
            if (RegisteredPath != null) return;

            RegisteredPath = MozaSeatResolver.ResolvePath(cabinPosition);
            Hub.Register(RegisteredPath, this);
        }

        public void OnCduData(string json) => SubmitScreenData(json);

        // MOZA v1 has no font upload (guide's 9030 channel, deferred).
        public void OnCduFont(string json) { }

        protected override void OnSetLcdDisplay(string address, string value)
        {
            if (address != ScreenAddress) return;
            SubmitScreenData(value);
        }

        // Annunciator LEDs go over the same panel-command channel as the screen, addressed by
        // a flat LED index (MozaMcduLed/MozaBoeingCduLed) rather than a byte+bit packed report -
        // joystick.json Outputs reuse "Bit" to carry that index (Byte is always 0).
        public override void UpdateOutputDeviceStates()
        {
            if (!RequiresOutputUpdate) return;
            RequiresOutputUpdate = false;
            PushLedStates();
        }

        private void PushLedStates()
        {
            foreach (var light in Lights)
            {
                ScreenControl.SetLed(light.Bit, light.State != 0);
            }
        }

        public override void ShowUserMessage(int messageCode, params string[] parameters)
        {
            try
            {
                SubmitScreenData(CduUserMessageFormatter.Format(messageCode, parameters));
            }
            catch (Exception ex)
            {
                Log.Instance.log($"MozaMcdu - Error on show user message: {ex.Message}", LogSeverity.Error);
            }
        }

        private void SubmitScreenData(string json)
        {
            ScreenControl.SubmitScreenData(json);
            LastSubmittedJson = json;
            NextScreenRefresh = DateTime.Now + ScreenRefreshInterval;
        }

        protected override void OnStop()
        {
            base.OnStop();
            ScreenControl.Stop();
        }

        public override void Shutdown()
        {
            if (RegisteredPath != null)
            {
                Hub.Unregister(RegisteredPath, this);
                RegisteredPath = null;
            }

            ScreenControl.Shutdown();
            base.Shutdown();
        }
    }
}