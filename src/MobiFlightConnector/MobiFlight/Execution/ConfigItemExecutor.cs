using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.OutputConfig;
using MobiFlight.Nvan;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MobiFlight.Execution
{
    public class ConfigItemExecutor
    {
#if ARCAZE
        private readonly ArcazeCache arcazeCache;
#endif
        private readonly FSUIPCCacheInterface fsuipcCache;
        private readonly SimConnectCacheInterface simConnectCache;
        private readonly XplaneCacheInterface xplaneCache;
        private readonly MobiFlightCacheInterface mobiFlightCache;
        private readonly ProSimCacheInterface proSimCache;
        private readonly NvanCacheInterface nvanCache;
        private readonly JoystickManager joystickManager;
        private readonly MidiBoardManager midiBoardManager;
        private readonly InputActionExecutionCache inputActionExecutionCache;
        private readonly List<IConfigItem> ConfigItems;
        private readonly OutputConfigItem ConfigItemInTestMode;

        public ConfigItemExecutor(
            List<IConfigItem> configItems,
#if ARCAZE
            ArcazeCache arcazeCache,
#endif
            FSUIPCCacheInterface fsuipcCache,
            SimConnectCacheInterface simConnectCache,
            XplaneCacheInterface xplaneCache,
            MobiFlightCacheInterface mobiFlightCache,
            ProSimCacheInterface proSimCache,
            NvanCacheInterface nvanCache,
            JoystickManager joystickManager,
            MidiBoardManager midiBoardManager,
            InputActionExecutionCache inputActionExecutionCache,
            OutputConfigItem configItemInTestMode)
        {
#if ARCAZE
            this.arcazeCache = arcazeCache;
#endif
            this.ConfigItems = configItems;
            this.fsuipcCache = fsuipcCache;
            this.simConnectCache = simConnectCache;
            this.xplaneCache = xplaneCache;
            this.proSimCache = proSimCache;
            this.nvanCache = nvanCache;
            this.mobiFlightCache = mobiFlightCache;
            this.joystickManager = joystickManager;
            this.midiBoardManager = midiBoardManager;
            this.inputActionExecutionCache = inputActionExecutionCache;
            this.ConfigItemInTestMode = configItemInTestMode;
        }

        // Runs the pipeline for one config:
        // read source -> modify (with config reference values) -> check preconditions -> display.
        // A test uses the test value instead of reading the source and skips the preconditions.
        public void Execute(OutputConfigItem cfg, ConcurrentDictionary<string, IConfigItem> updatedValues, bool isTest = false)
        {
            // inactive configs are not executed, but can still be tested
            if (!cfg.Active && !isTest) return;

            var originalCfg = cfg.Clone() as ConfigItem;

            // A config in test mode is skipped by the regular execution
            if (!isTest && ConfigItemInTestMode != null && ConfigItemInTestMode.GUID == cfg.GUID)
            {
                cfg.Status[ConfigItemStatusType.Test] = "TESTING";
                if (!cfg.Equals(originalCfg))
                {
                    updatedValues[cfg.GUID] = cfg;
                }
                return;
            }

            ConfigRefChecker.UpdateStatus(cfg, ConfigItems);

            // 1. Read source - a test uses the test value instead
            var value = isTest ? cfg.TestValue.Clone() as ConnectorValue : ReadSource(cfg);
            if (value == null)
            {
                // Source read error, stop further evaluation
                if (!originalCfg.Equals(cfg))
                {
                    updatedValues[cfg.GUID] = cfg;
                }
                return;
            }

            var processedValue = value;
            cfg.RawValue = value.ToString();
            cfg.Value = processedValue.ToString();

            // 2. Modify, using the config reference values
            List<ConfigRefValue> configRefs = GetRefs(cfg.ConfigRefs);
            cfg.Status.Remove(ConfigItemStatusType.Modifier);

            try
            {
                foreach (var modifier in cfg.Modifiers.Items.Where(m => m.Active))
                {
                    processedValue = modifier.Apply(processedValue, configRefs);
                }

                cfg.Value = processedValue.ToString();
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Transform error ({cfg.Name}): {ex.Message}", LogSeverity.Error);
                cfg.Status[ConfigItemStatusType.Modifier] = ex.Message;
                if (!cfg.Equals(originalCfg))
                {
                    updatedValues[cfg.GUID] = cfg;
                }

                // We used to `continue` here
                // but we want to evaluate the Precondition
                // so keep continuing
            }

            // 3. Check preconditions - a test always displays
            try
            {
                var precondition = true;
                if (!isTest && !PreconditionChecker.CheckPrecondition(cfg, processedValue, ConfigItems, arcazeCache, mobiFlightCache))
                {
                    if (!cfg.Preconditions.ExecuteOnFalse)
                    {
                        cfg.Status[ConfigItemStatusType.Precondition] = "not satisfied";
                        if (!cfg.Equals(originalCfg))
                        {
                            updatedValues[cfg.GUID] = cfg;
                        }
                        precondition = false;
                    }
                    else
                    {
                        processedValue.type = FSUIPCOffsetType.String;
                        processedValue.String = cfg.Preconditions.FalseCaseValue;
                    }
                }

                if (precondition)
                {
                    cfg.Status.Remove(ConfigItemStatusType.Precondition);

                    // 4. Display - wrap in try-catch as device errors occur here
                    try
                    {
                        ExecuteDisplay(processedValue.ToString(), cfg);
                    }
                    catch (JoystickNotConnectedException jEx)
                    {
                        Log.Instance.log($"Joystick not connected ({cfg.Name}): {jEx.Message}", LogSeverity.Error);
                        cfg.Status[ConfigItemStatusType.Device] = "NotConnected";
                    }
                    catch (MidiBoardNotConnectedException mEx)
                    {
                        Log.Instance.log($"MIDI board not connected ({cfg.Name}): {mEx.Message}", LogSeverity.Error);
                        cfg.Status[ConfigItemStatusType.Device] = "NotConnected";
                    }
                    catch (ConfigErrorException cEx)
                    {
                        // ConfigErrorException indicates a device configuration issue (e.g., serial null, address null)
                        Log.Instance.log($"Configuration error ({cfg.Name}): {cEx.Message}", LogSeverity.Error);
                        cfg.Status[ConfigItemStatusType.Device] = "ConfigError";
                    }
                    catch (Exception exc)
                    {
                        // Unexpected error during device execution
                        Log.Instance.log($"Error during execution ({cfg.Name}): {exc.Message}", LogSeverity.Error);
                        cfg.Status[ConfigItemStatusType.Device] = "ExecutionError";
                    }
                }
            }
            catch (Exception exc)
            {
                // Error during precondition check
                Log.Instance.log($"Precondition check error ({cfg.Name}): {exc.Message}", LogSeverity.Error);
                cfg.Status[ConfigItemStatusType.Precondition] = "Error";
            }

            // Update the values dictionary - wrap in try-catch to handle any unexpected issues
            try
            {
                if (!originalCfg.Equals(cfg))
                {
                    updatedValues[cfg.GUID] = cfg;
                }
            }
            catch (Exception exc)
            {
                // Extremely unlikely, but handle any issues updating the dictionary
                Log.Instance.log($"Error updating config values ({cfg.Name}): {exc.Message}", LogSeverity.Error);
            }
        }

        public void ExecuteTestOn(OutputConfigItem cfg, ConnectorValue value = null)
        {
            if (cfg?.Device?.Type == null) return;

            switch (cfg.Device)
            {
                case OutputConfig.Stepper stepper:
                    ExecuteDisplay(value?.ToString() ?? stepper.TestValue.ToString(), cfg);
                    break;

                case OutputConfig.Servo servo:
                    ExecuteDisplay(value?.ToString() ?? servo.Max, cfg);
                    break;

                case LedModule:
                case LcdDisplay:
                    ExecuteDisplay(value?.ToString() ?? "1234567890", cfg);
                    break;

                case ShiftRegister:
                    ExecuteDisplay(value?.ToString() ?? "1", cfg);
                    break;

                case OutputConfig.CustomDevice:
                    ExecuteDisplay(value?.ToString() ?? "1", cfg);
                    break;

                default:
                    ExecuteDisplay(value?.ToString() ?? "255", cfg);
                    break;
            }

            cfg.Status[ConfigItemStatusType.Test] = "TEST_EXECUTION";
            // value-only update, cfg may be an unsaved draft of the listed item
            MessageExchange.Instance.Publish(new ConfigValueRawAndFinalUpdate(new ConfigValueOnlyItem(cfg)));
        }

        public void ExecuteTestOff(OutputConfigItem cfg)
        {
            if (cfg?.Device?.Type == null) return;

            OutputConfigItem offCfg = (OutputConfigItem)cfg.Clone();

            switch (offCfg.Device)
            {
                case Servo servo:
                    ExecuteDisplay(servo.Min, offCfg);
                    break;

                case LcdDisplay lcdDisplay:
                    lcdDisplay.Lines.Clear();
                    lcdDisplay.Lines.Add(new string(' ', 20 * 4));
                    ExecuteDisplay(new string(' ', 20 * 4), offCfg);
                    break;

                case ShiftRegister:
                    ExecuteDisplay("0", offCfg);
                    break;

                case LedModule ledModule:
                    ledModule.DisplayLedDecimalPoints = new List<string>();
                    ExecuteDisplay("        ", offCfg);
                    break;

                default:
                    ExecuteDisplay("0", offCfg);
                    break;
            }

            cfg.Status.Remove(ConfigItemStatusType.Test);
            MessageExchange.Instance.Publish(new ConfigValueRawAndFinalUpdate(new ConfigValueOnlyItem(cfg)));
        }

        // Reads the current value from the config's source.
        // Returns null if reading failed, the status of the config tells why.
        private ConnectorValue ReadSource(OutputConfigItem cfg)
        {
            // If not connected to the sim show an error message
            if (cfg.Source is FsuipcSource && !fsuipcCache.IsConnected())
            {
                cfg.Status[ConfigItemStatusType.Source] = "FSUIPC_NOT_AVAILABLE";
            }
            else if (cfg.Source is SimConnectSource && !simConnectCache.IsConnected())
            {
                cfg.Status[ConfigItemStatusType.Source] = "SIMCONNECT_NOT_AVAILABLE";
            }
            else if (cfg.Source is XplaneSource && !xplaneCache.IsConnected())
            {
                cfg.Status[ConfigItemStatusType.Source] = "XPLANE_NOT_AVAILABLE";
            }
            else if (cfg.Source is ProSimSource && !proSimCache.IsConnected())
            {
                cfg.Status[ConfigItemStatusType.Source] = "PROSIM_NOT_AVAILABLE";
            }
            else if (cfg.Source is NvanSource && !nvanCache.IsConnected())
            {
                cfg.Status[ConfigItemStatusType.Source] = "NVAN_NOT_AVAILABLE";
            }
            else
            {
                cfg.Status.Remove(ConfigItemStatusType.Source);
            }

            // Read value from source - wrap in try-catch to handle source read errors
            try
            {
                // this case is new since we can unset the source in the UI
                // without source, a config can still be processed
                // and modifiers and config references can be evaluated
                // and the final value can be sent to the device
                if (cfg.Source == null) return new ConnectorValue();

                return ExecuteRead(cfg);
            }
            catch (Exception ex)
            {
                // Error reading from source (FSUIPC, SimConnect, XPlane, ProSim, NVAN, Variables)
                Log.Instance.log($"Source read error ({cfg.Name}): {ex.Message}", LogSeverity.Error);
                cfg.Status[ConfigItemStatusType.Source] = "ReadError";
                return null;
            }
        }

        private ConnectorValue ExecuteRead(OutputConfigItem cfg)
        {
            ConnectorValue result = new ConnectorValue();

            if (cfg.Source is FsuipcSource)
            {
                result = FsuipcHelper.executeRead((cfg.Source as FsuipcSource).FSUIPC, fsuipcCache);
            }
            else if (cfg.Source is VariableSource)
            {
                var source = cfg.Source as VariableSource;
                if (source.MobiFlightVariable.TYPE == MobiFlightVariable.TYPE_NUMBER)
                {
                    result.type = FSUIPCOffsetType.Float;
                    result.Float64 = mobiFlightCache.GetMobiFlightVariable(source.MobiFlightVariable.Name).Number;
                }
                else if (source.MobiFlightVariable.TYPE == MobiFlightVariable.TYPE_STRING)
                {
                    result.type = FSUIPCOffsetType.String;
                    result.String = mobiFlightCache.GetMobiFlightVariable(source.MobiFlightVariable.Name).Text;
                }
            }
            else if (cfg.Source is XplaneSource)
            {
                var source = cfg.Source as XplaneSource;
                result.type = FSUIPCOffsetType.Float;
                result.Float64 = xplaneCache.readDataRef(source.XplaneDataRef.Path);
            }
            else if (cfg.Source is SimConnectSource)
            {
                var source = cfg.Source as SimConnectSource;
                result.type = simConnectCache.GetSimVar(source.SimConnectValue.Value, out result.String, out result.Float64);
            }
            else if (cfg.Source is ProSimSource)
            {
                var source = cfg.Source as ProSimSource;
                var datarefValue = proSimCache.readDataref(source.ProSimDataRef.Path);
                if (datarefValue is string)
                {
                    result.type = FSUIPCOffsetType.String;
                    result.String = datarefValue as string;
                }
                else
                {
                    result.type = FSUIPCOffsetType.Float;
                    result.Float64 = (double)datarefValue;
                }
            }
            else if (cfg.Source is NvanSource)
            {
                var source = cfg.Source as NvanSource;
                var datarefValue = nvanCache.readDataref(source.NvanDataRef.Path);
                if (datarefValue is string text)
                {
                    result.type = FSUIPCOffsetType.String;
                    result.String = text;
                }
                else
                {
                    result.type = FSUIPCOffsetType.Float;
                    result.Float64 = Convert.ToDouble(datarefValue);
                }
            }
            else
            {
                Log.Instance.log("Unknown source type: " + cfg.Source?.SourceType ?? "none", LogSeverity.Error);
            }

            return result;
        }

        private string ExecuteDisplay(string value, OutputConfigItem cfg)
        {
            string serial = cfg.Controller?.Serial;
            var hasNoValidDeviceConfigured = (serial == null || cfg.Device == null);

            if (hasNoValidDeviceConfigured && !cfg.HasInputAction)
            {
                return value.ToString();
            }

            if (cfg.HasInputAction)
            {
                double dValue = 0;
                var isNumericValue = double.TryParse(
                    value,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out dValue
                );

                List<ConfigRefValue> cfgRefs = GetRefs(cfg.ConfigRefs);
                CacheCollection cacheCollection = new CacheCollection()
                {
                    fsuipcCache = fsuipcCache,
                    simConnectCache = simConnectCache,
                    moduleCache = mobiFlightCache,
                    xplaneCache = xplaneCache,
                    proSimCache = proSimCache,
                    nvanCache = nvanCache,
                    joystickManager = joystickManager,
                };

                if (cfg.ButtonInputConfig != null)
                    inputActionExecutionCache.Execute(
                        cfg.ButtonInputConfig,
                        cacheCollection,
                        new InputEventArgs() { Value = dValue, StrValue = isNumericValue ? null : value },
                        cfgRefs
                    );
                else
                {
                    inputActionExecutionCache.Execute(
                        cfg.AnalogInputConfig,
                        cacheCollection,
                        new InputEventArgs() { Value = dValue, StrValue = isNumericValue ? null : value },
                        cfgRefs
                    );
                }
            }
            else if (SerialNumber.IsJoystickSerial(serial))
            {
                var joystick = joystickManager.GetJoystickBySerial(serial);

                if (joystick == null)
                {
                    var joystickName = cfg.Controller.Name;
                    return i18n._tr($"{joystickName} not connected");
                }

                switch (cfg.Device.Type)
                {
                    case OutputConfig.LcdDisplay.DeprecatedType:
                        var lcdDisplay = cfg.Device as LcdDisplay;
                        joystick.SetLcdDisplay(lcdDisplay.Address, value);
                        joystick.UpdateOutputDeviceStates();
                        joystick.Update();
                        break;

                    default: // LED Output
                        int intState = ParseValue(value);
                        byte state = (byte)Math.Max(Math.Min(255, intState), 0);

                        // Hid/Joystick Controller now also support multiple output pins,
                        // separated by a pipe character (|).
                        var pins = DeviceReference.SplitNames((cfg.Device as Output).Pin);

                        foreach (var pin in pins)
                        {
                            joystick.SetOutputDeviceState(pin, state);
                        }

                        joystick.UpdateOutputDeviceStates();
                        joystick.Update();
                        break;
                }

            }
            else if (SerialNumber.IsMidiBoardSerial(serial))
            {
                MidiBoard midiBoard = midiBoardManager.GetMidiBoardBySerial(serial);
                if (midiBoard == null)
                {
                    var midiBoardName = cfg.Controller.Name;
                    return i18n._tr($"{midiBoardName} not connected");
                    // throw new MidiBoardNotConnectedException(i18n._tr($"{midiBoardName} not connected"));
                }

                byte state = 0;
                if (value != "0") state = 1;

                // Midi Controller now also support multiple output pins,
                // separated by a pipe character (|).
                var pins = DeviceReference.SplitNames((cfg.Device as Output).Pin);
                
                foreach (var pin in pins)
                {
                    midiBoard.SetOutputDeviceState(pin, state);
                }
            }
            else if (SerialNumber.IsArcazeSerial(serial))
            {
#if ARCAZE
                switch (cfg.Device)
                {
                    case LedModule device:
                        var val = value.PadRight(device.DisplayLedDigits.Count, device.DisplayLedPaddingChar[0]);
                        if (device.DisplayLedPadding) val = value.PadLeft(device.DisplayLedPadding ? device.DisplayLedDigits.Count : 0, device.DisplayLedPaddingChar[0]);
                        var (arcazeAddress, arcazeConnector) = device.SplitAddress();
                        arcazeCache.setDisplay(
                            serial,
                            arcazeAddress,
                            arcazeConnector,
                            device.DisplayLedDigits,
                            device.DisplayLedDecimalPoints,
                            val);
                        break;

                    default:
                        var arcazeValue = value != "0" ? (cfg.Device as Output).Brightness.ToString() : "0";
                        foreach (var pin in DeviceReference.SplitNames((cfg.Device as Output).Pin))
                        {
                            arcazeCache.setValue(serial, pin, arcazeValue);
                        }
                        break;
                }
#endif
            }
            else
            {
                switch (cfg.Device)
                {
                    case LedModule device:

                        var (ledName, ledModule) = device.SplitAddress();
                        var decimalCount = value.Count(c => c == '.');

                        var val = value.PadRight(device.DisplayLedDigits.Count + decimalCount, device.DisplayLedPaddingChar[0]);
                        var decimalPoints = new List<string>(device.DisplayLedDecimalPoints);

                        if (device.DisplayLedPadding)
                        {
                            val = value.PadLeft(device.DisplayLedPadding
                                    ? device.DisplayLedDigits.Count + decimalCount
                                    : 0, device.DisplayLedPaddingChar[0]);
                        }

                        if (!string.IsNullOrEmpty(device.DisplayLedBrightnessReference))
                        {
                            string refValue = FindValueForRef(device.DisplayLedBrightnessReference);

                            mobiFlightCache.SetDisplayBrightness(
                                serial,
                                ledName,
                                ledModule,
                                refValue
                                );
                        }

                        var reverse = device.DisplayLedReverseDigits;

                        mobiFlightCache.SetDisplay(
                            serial,
                            ledName,
                            ledModule,
                            device.DisplayLedDigits,
                            decimalPoints,
                            val,
                            reverse);

                        break;

                    case OutputConfig.Stepper stepper:
                        mobiFlightCache.SetStepper(
                            serial,
                            stepper.Address,
                            value,
                            stepper.InputRev,
                            stepper.OutputRev,
                            stepper.CompassMode,
                            stepper.Speed,
                            stepper.Acceleration
                        );
                        break;

                    case OutputConfig.Servo servo:
                        mobiFlightCache.SetServo(
                            serial,
                            servo.Address,
                            value,
                            int.Parse(servo.Min),
                            int.Parse(servo.Max),
                            Byte.Parse(servo.MaxRotationPercent)
                        );
                        break;

                    case LcdDisplay lcdDisplay:
                        mobiFlightCache.SetLcdDisplay(
                            serial,
                            lcdDisplay,
                            value,
                            GetRefs(cfg.ConfigRefs)
                            );
                        break;

                    case ShiftRegister shiftRegister:
                        if (serial != null)
                        {
                            string outputValueShiftRegister = value;

                            if (outputValueShiftRegister != "0" && !shiftRegister.PWM)
                            {
                                outputValueShiftRegister = shiftRegister.Brightness.ToString();
                            }

                            mobiFlightCache.SetShiftRegisterOutput(
                                serial,
                                shiftRegister.Address,
                                shiftRegister.Pin,
                                outputValueShiftRegister);
                        }
                        break;

                    case OutputConfig.CustomDevice customDevice:
                        mobiFlightCache.Set(serial, customDevice, value);
                        break;

                    case Output output:
                        string outputValue = value;

                        if (outputValue != "0" && !output.PwmMode)
                            outputValue = output.Brightness.ToString();

                        foreach (var pin in DeviceReference.SplitNames(output.Pin))
                        {
                            mobiFlightCache.SetValue(serial, pin, outputValue);
                        }
                        break;
                }
            }

            return value.ToString();
        }

        private List<ConfigRefValue> GetRefs(ConfigRefList configRefs)
        {
            List<ConfigRefValue> result = new List<ConfigRefValue>();
            foreach (ConfigRef c in configRefs)
            {
                if (!c.Active) continue;
                String s = FindValueForRef(c.Ref);
                if (s == null) continue;
                result.Add(new ConfigRefValue(c, s));
            }
            return result;
        }

        private String FindValueForRef(String refId)
        {
            String result = null;
            foreach (var cfg in ConfigItems)
            {
                if (cfg.GUID != refId) continue;

                if (!cfg.Active) break;

                if (cfg.Value == null) break;

                string value = cfg.Value;

                if (value == "") break;
                result = value;
            }
            return result;
        }

        internal static int ParseValue(string value)
        {
            double doubleState = 0;
            if (value != "0")
            {
                if (!double.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out doubleState))
                {
                    doubleState = 1;
                }
            }

            return (int)doubleState;
        }
    }
}