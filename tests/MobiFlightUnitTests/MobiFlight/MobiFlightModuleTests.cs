using CommandMessenger;
using CommandMessenger.Transport;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class MobiFlightModuleTests
    {
        private Mock<ILogAppender> _mockLogAppender;
        private LogSeverity _logSeverity;

        [TestInitialize]
        public void SetUp()
        {
            _mockLogAppender = new Mock<ILogAppender>();
            Log.Instance.Enabled = true;
            _logSeverity = Log.Instance.Severity;
            Log.Instance.Severity = LogSeverity.Debug;
            Log.Instance.ClearAppenders();
            Log.Instance.AddAppender(_mockLogAppender.Object);
        }

        [TestCleanup]
        public void TearDown()
        {
            Log.Instance.ClearAppenders();
            Log.Instance.Severity = _logSeverity;
            Log.Instance.Enabled = false;
        }

        [TestMethod()]
        [Ignore]
        public void MobiFlightModuleTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void UpdateConfigTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void ConnectTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void ResetBoardTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void LoadConfigTest()
        {
            Assert.Fail();
            /*
            MobiFlight.Config.Config config = new Config.Config();
            MobiFlightModule module = new MobiFlightModule("COM1", BoardDefinitions.GetBoardByMobiFlightType("asrduino_mega"));
            module.Config = config;
            config.Items.Add(new MobiFlightOutput() { })
            module.LoadConfig();

            // do the check for two devices with the same name
            */
        }

        [TestMethod()]
        public void GenerateUniqueDeviceNameTest()
        {
            List<String> UsedKeys = new List<String>()
            {
            };

            // Test with no Used Keys
            Assert.AreEqual("TestDevice", MobiFlightModule.GenerateUniqueDeviceName(UsedKeys.ToArray(), "TestDevice"), "Name is not as expected.");

            UsedKeys.Add("TestDevice");
            Assert.AreEqual("TestDevice 1", MobiFlightModule.GenerateUniqueDeviceName(UsedKeys.ToArray(), "TestDevice"), "Name is not as expected.");

            UsedKeys.Add("TestDevice 2");
            Assert.AreEqual("TestDevice 1", MobiFlightModule.GenerateUniqueDeviceName(UsedKeys.ToArray(), "TestDevice"), "Name is not as expected.");

            UsedKeys.Add("TestDevice 1");
            Assert.AreEqual("TestDevice 3", MobiFlightModule.GenerateUniqueDeviceName(UsedKeys.ToArray(), "TestDevice"), "Name is not as expected.");

            Assert.AreEqual("TestDevice 1 1", MobiFlightModule.GenerateUniqueDeviceName(UsedKeys.ToArray(), "TestDevice 1"), "Name is not as expected.");
        }

        [TestMethod()]
        public void IsValidDeviceNameTest()
        {
            // Arrange & Act & Assert - Valid names
            Assert.IsTrue(MobiFlightModule.IsValidDeviceName("TestDevice"), "Valid device name should return true.");
            Assert.IsTrue(MobiFlightModule.IsValidDeviceName("Device123"), "Valid device name with numbers should return true.");
            Assert.IsTrue(MobiFlightModule.IsValidDeviceName("a"), "Single character device name should return true.");
            Assert.IsTrue(MobiFlightModule.IsValidDeviceName("1234567890123456"), "16-character device name should return true.");

            // Arrange & Act & Assert - Invalid characters
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("a/"), "Device name with '/' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test:Device"), "Device name with ':' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test.Device"), "Device name with '.' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test;Device"), "Device name with ';' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test,Device"), "Device name with ',' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test#Device"), "Device name with '#' should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("Test|Device"), "Device name with '|' should return false.");

            // Arrange & Act & Assert - Too long
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("12345678901234567"), "Device name longer than 16 characters should return false.");
            Assert.IsFalse(MobiFlightModule.IsValidDeviceName("VeryLongDeviceName"), "Device name longer than 16 characters should return false.");
        }

        [TestMethod()]
        [Ignore]
        public void DisconnectTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void InitUploadAndReturnUploadPortTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SetPinTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SetDisplayTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SetServoTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SetStepperTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void ResetStepperTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void RetriggerTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetInfoTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SaveNameTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SaveConfigTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedDevicesTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedOutputDeviceTypesTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedInputDeviceTypesTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedInputDevicesTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GenerateNewSerialTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void HasFirmwareFeatureTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void StopTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        public void GetFreePinsTest()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            MobiFlightModule o = new MobiFlightModule("COM1", board);
            o.Config = new Firmware.Config();

            Assert.HasCount(board.Pins.Count(), o.GetFreePins(), "Number of free pins is wrong");
            o.Config.Items.Add(new Firmware.Button() { Name = "Test", Pin = "2" });
            o.Config.Items.Add(new Firmware.Button() { Name = "Test", Pin = "5" });

            Assert.HasCount(board.Pins.Count() - o.Config.Items.Count, o.GetFreePins(), "Number of free pins is wrong");
            Assert.IsFalse(o.GetFreePins().Exists(x => x.Pin == 2), "Used pin still available");
            Assert.IsFalse(o.GetFreePins().Exists(x => x.Pin == 5), "Used pin still available");
            Assert.IsTrue(o.GetFreePins().Exists(x => x.Pin == 52), "Free pin not available");

            (o.Config.Items[0] as Firmware.Button).Pin = "3";
            Assert.IsFalse(o.GetFreePins().Exists(x => x.Pin == 3), "Used pin still available");
            Assert.IsTrue(o.GetFreePins().Exists(x => x.Pin == 2), "Free pin not available");

            board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Uno");
            o = new MobiFlightModule("COM1", board);
            o.Config = new Firmware.Config();
            Assert.IsTrue(o.GetFreePins().Exists(x => x.Pin == 13), "Free pin not available");
            Assert.IsFalse(o.GetFreePins().Exists(x => x.Pin == 52), "Invalid pin available");
        }

        [TestMethod()]
        public void MobiFlightModuleType()
        {
            BoardDefinitions.LoadDefinitions();
            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            MobiFlightModule o = new MobiFlightModule("COM1", board);

            // Default use case
            // Information based on board description
            // Arduino type returned
            Assert.AreEqual("Arduino Mega 2560", o.Type, "Wrong module type");

            // Setting state manually like if GetInfo() was called.
            o.Version = "1.0.0";
            o.Serial = "SN-123-123";
            // MobiFlight type returned
            Assert.AreEqual("MobiFlight Mega", o.Type, "Wrong module type");

            var portDetails = new PortDetails()
            {
                Board = board,
                HardwareId = "VID_1A86&PID_7523&REV_0264",
                Name = "COM1"
            };

            // Type if ambiguous matches
            var moduleInfo = new MobiFlightModuleInfo()
            {
                Port = portDetails.Name,
                Type = MobiFlightModule.TYPE_UNKNOWN,
                Name = MobiFlightModule.TYPE_UNKNOWN,
                Board = portDetails.Board,
                HardwareId = portDetails.HardwareId
            };

            o = new MobiFlightModule(moduleInfo);
            Assert.AreEqual(MobiFlightModule.TYPE_COMPATIBLE, o.Type, "Wrong module type");

            // Setting state manually like if GetInfo() was called.
            o.Version = "1.0.0";
            o.Serial = "SN-123-123";
            // MobiFlight type returned
            Assert.AreEqual("MobiFlight Mega", o.Type, "Wrong module type");
        }

        [TestMethod()]
        [Ignore]
        public void SetDisplayBrightnessTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void SetLcdDisplayTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedDevicesStatisticsTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void getPwmPinsTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetConnectedOutputDevicesTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        [Ignore]
        public void GetPinsTest()
        {
            Assert.Fail();
        }

        [TestMethod()]
        public void FirmwareRequiresUpdateTest()
        {
            BoardDefinitions.LoadDefinitions();
            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.IsNotNull(board, "Board not found");

            var o = new MobiFlightModule("COM1", board);
            o.Version = "1.0.0";
            Assert.IsTrue(o.FirmwareRequiresUpdate(), "Firmware version requires update.");

            o.Version = "999.0.0";
            Assert.IsFalse(o.FirmwareRequiresUpdate(), "Firmware version does NOT require update.");

            // special case
            // Dev Build
            o.Version = "0.0.1";
            Assert.IsFalse(o.FirmwareRequiresUpdate(), "Firmware version does NOT require update. Dev Build 0.0.1");
        }

        [TestMethod()]
        public void Encoder_RaisesCorrectEncoderInputEvent()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            var module = new MobiFlightModule("COM1", board)
            {
                Serial = "SN-123-123",
                Name = "TestBoard",
                // These two fields make it a MobiFlight Board
                // It will report the MobiFlight Type instead of the Arduino Type
                CoreVersion = "1.0.0",
                Version = "1.0.0"
            };

            InputEventArgs capturedArgs = null;
            module.OnInputDeviceAction += (sender, e) => capturedArgs = e;

            var command = new ReceivedCommand(new string[] {
                "6", // EncoderChange
                "Encoder",
                "0"
            });

            var methodInfo = typeof(MobiFlightModule).GetMethod("OnEncoderChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(methodInfo, "Expected private method OnEncoderChange to exist.");
            methodInfo.Invoke(module, new object[] { command });

            // Assert
            Assert.IsNotNull(capturedArgs, "OnInputDeviceAction was not raised.");
            Assert.AreEqual(DeviceType.Encoder, capturedArgs.InputType, "Encoder should be reported as Encoder type");
            Assert.AreEqual(DeviceType.Encoder, capturedArgs.Device.Type, "Encoder should be reported as Encoder events");
            Assert.AreEqual("Encoder", capturedArgs.Device.Name, "Encoder have name");
            Assert.AreEqual(0, capturedArgs.Value, "Encoder should report 0 (ON LEFT)");
            Assert.AreEqual("SN-123-123", capturedArgs.Controller.Serial, "Controller serial should match");
            Assert.AreEqual("TestBoard", capturedArgs.Controller.Name, "Controller name should match");
        }

        [TestMethod()]
        public void InputMultiplexerChange_RaisesCorrectButtonInputEvent()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            var module = new MobiFlightModule("COM1", board)
            {
                Serial = "SN-123-123",
                Name = "TestBoard",
                // These two fields make it a MobiFlight Board
                // It will report the MobiFlight Type instead of the Arduino Type
                CoreVersion = "1.0.0",
                Version = "1.0.0"
            };

            InputEventArgs capturedArgs = null;
            module.OnInputDeviceAction += (sender, e) => capturedArgs = e;

            var command = new ReceivedCommand(new string[] {
                "30",
                "InputMultiplexer",
                "2",
                "0"
            });

            var methodInfo = typeof(MobiFlightModule).GetMethod("OnInputMultiplexerChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(methodInfo, "Expected private method OnInputMultiplexerChange to exist.");
            methodInfo.Invoke(module, new object[] { command });

            // Assert
            Assert.IsNotNull(capturedArgs, "OnInputDeviceAction was not raised.");
            Assert.AreEqual(DeviceType.Button, capturedArgs.InputType, "Input Multiplexer should be reported as Button type");
            Assert.AreEqual(DeviceType.Button, capturedArgs.Device.Type, "Input Multiplexer should be reported as Button events");
            Assert.AreEqual("InputMultiplexer:2", capturedArgs.Device.Name, "Input Multiplexer have name and sub-pin combined");
            Assert.AreEqual(0, capturedArgs.Value, "Input Multiplexer should report 0 (ON PRESS)");
            Assert.AreEqual("SN-123-123", capturedArgs.Controller.Serial, "Controller serial should match");
            Assert.AreEqual("TestBoard", capturedArgs.Controller.Name, "Controller name should match");
        }

        [TestMethod()]
        public void InputShiftRegisterChange_RaisesCorrectButtonInputEvent()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            var module = new MobiFlightModule("COM1", board)
            {
                Serial = "SN-123-123",
                Name = "TestBoard",
                // These two fields make it a MobiFlight Board
                // It will report the MobiFlight Type instead of the Arduino Type
                CoreVersion = "1.0.0",
                Version = "1.0.0"
            };

            InputEventArgs capturedArgs = null;
            module.OnInputDeviceAction += (sender, e) => capturedArgs = e;

            var command = new ReceivedCommand(new string[] {
                "29",
                "InputShiftRegister",
                "2",
                "0"
            });

            var methodInfo = typeof(MobiFlightModule).GetMethod("OnInputShiftRegisterChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(methodInfo, "Expected private method OnInputShiftRegisterChange to exist.");
            methodInfo.Invoke(module, new object[] { command });

            // Assert
            Assert.IsNotNull(capturedArgs, "OnInputDeviceAction was not raised.");
            Assert.AreEqual(DeviceType.Button, capturedArgs.InputType, "Input Shift Register should be reported as Button type");
            Assert.AreEqual(DeviceType.Button, capturedArgs.Device.Type, "Input Shift Register should be reported as Button events");
            Assert.AreEqual("InputShiftRegister:2", capturedArgs.Device.Name, "Input Shift Register have name and sub-pin combined");
            Assert.AreEqual(0, capturedArgs.Value, "Input Shift Register should report 0 (ON PRESS)");
            Assert.AreEqual("SN-123-123", capturedArgs.Controller.Serial, "Controller serial should match");
            Assert.AreEqual("TestBoard", capturedArgs.Controller.Name, "Controller name should match");
        }

        [TestMethod()]
        public void Button_RaisesCorrectButtonInputEvent()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            var module = new MobiFlightModule("COM1", board)
            {
                Serial = "SN-123-123",
                Name = "TestBoard",
                // These two fields make it a MobiFlight Board
                // It will report the MobiFlight Type instead of the Arduino Type
                CoreVersion = "1.0.0",
                Version = "1.0.0"
            };

            InputEventArgs capturedArgs = null;
            module.OnInputDeviceAction += (sender, e) => capturedArgs = e;

            var command = new ReceivedCommand(new string[] {
                "7", // ButtonChange
                "Button",
                "0"
            });

            var methodInfo = typeof(MobiFlightModule).GetMethod("OnButtonChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(methodInfo, "Expected private method OnButtonChange to exist.");
            methodInfo.Invoke(module, new object[] { command });

            // Assert
            Assert.IsNotNull(capturedArgs, "OnInputDeviceAction was not raised.");
            Assert.AreEqual(DeviceType.Button, capturedArgs.InputType, "Button should be reported as Button type");
            Assert.AreEqual(DeviceType.Button, capturedArgs.Device.Type, "Button should be reported as Button events");
            Assert.AreEqual("Button", capturedArgs.Device.Name, "Button have name");
            Assert.AreEqual(0, capturedArgs.Value, "Button should report 0 (ON PRESS)");
            Assert.AreEqual("SN-123-123", capturedArgs.Controller.Serial, "Controller serial should match");
            Assert.AreEqual("TestBoard", capturedArgs.Controller.Name, "Controller name should match");
        }

        [TestMethod()]
        public void AnalogInput_RaisesCorrectAnalogInputEvent()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");

            var module = new MobiFlightModule("COM1", board)
            {
                Serial = "SN-123-123",
                Name = "TestBoard",
                // These two fields make it a MobiFlight Board
                // It will report the MobiFlight Type instead of the Arduino Type
                CoreVersion = "1.0.0",
                Version = "1.0.0"
            };

            InputEventArgs capturedArgs = null;
            module.OnInputDeviceAction += (sender, e) => capturedArgs = e;

            var command = new ReceivedCommand(new string[] {
                "28", // AnalogChange
                "AnalogInput",
                "768"
            });

            var methodInfo = typeof(MobiFlightModule).GetMethod("OnAnalogChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(methodInfo, "Expected private method OnAnalogChange to exist.");
            methodInfo.Invoke(module, new object[] { command });

            // Assert
            Assert.IsNotNull(capturedArgs, "OnInputDeviceAction was not raised.");
            Assert.AreEqual(DeviceType.AnalogInput, capturedArgs.InputType, "AnalogInput should be reported as Analog type");
            Assert.AreEqual(DeviceType.AnalogInput, capturedArgs.Device.Type, "AnalogInput should be reported as Analog events");
            Assert.AreEqual("AnalogInput", capturedArgs.Device.Name, "AnalogInput have name");
            Assert.AreEqual(768, capturedArgs.Value, "AnalogInput should report 768");
            Assert.AreEqual("SN-123-123", capturedArgs.Controller.Serial, "Controller serial should match");
            Assert.AreEqual("TestBoard", capturedArgs.Controller.Name, "Controller name should match");
        }

        #region Stop Tests

        [TestMethod()]
        public void Stop_WaitsConfiguredDelayBetweenDeviceStopMessages()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.IsNotNull(board, "Board not found.");

            var module = new MobiFlightModule("COM1", board)
            {
                Version = "1.0.0"
            };

            // Mark the module as connected so Stop() enters the device loop.
            var connectedField = typeof(MobiFlightModule).GetField(
                "connected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(connectedField, "connected field should exist.");
            connectedField.SetValue(module, true);

            // Use a larger delay so the test is deterministic and still fast.
            var delayField = typeof(MobiFlightModule).GetField(
                "StopDelayInMs",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(delayField, "StopDelayInMs field should exist.");
            const int TestDelayMs = 50;
            delayField.SetValue(module, TestDelayMs);

            var stopwatch = Stopwatch.StartNew();
            var stopTimes = new List<TimeSpan>();

            var outputs = (Dictionary<string, MobiFlightOutput>)typeof(MobiFlightModule)
                .GetField("outputs", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(module);

            outputs.Add("Output1", new TestOutput
            {
                OnSet = _ => stopTimes.Add(stopwatch.Elapsed)
            });
            outputs.Add("Output2", new TestOutput
            {
                OnSet = _ => stopTimes.Add(stopwatch.Elapsed)
            });

            // Act
            module.Stop();

            // Assert
            Assert.HasCount(2, stopTimes, "Both devices should have been stopped.");

            var interval = stopTimes[1] - stopTimes[0];
            Assert.IsGreaterThanOrEqualTo(
                TestDelayMs,
                interval.TotalMilliseconds, $"Expected interval of at least {TestDelayMs}ms, was {interval.TotalMilliseconds}ms.");
            Assert.IsLessThan(
                TestDelayMs *2 ,
                interval.TotalMilliseconds, $"Expected interval below {TestDelayMs *2}ms, was {interval.TotalMilliseconds}ms.");
        }

        [TestMethod()]
        public void Stop_ShouldStopDevices_WhenModuleIsFresh()
        {
            // Arrange
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);

            // Act
            module.Stop();

            // Assert
            Assert.HasCount(1, setValues, "A fresh board may show stale data, so the first Stop should run.");
        }

        [TestMethod()]
        public void Stop_ShouldNotStopAgain_WhenNothingWasWrittenSinceLastStop()
        {
            // Arrange
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);
            module.Stop();

            // Act
            module.Stop();
            module.Stop();

            // Assert
            Assert.HasCount(1, setValues, "Repeated Stop calls should not send to the board again.");
        }

        [TestMethod()]
        public void Stop_ShouldStopAgain_WhenPinWasSetSinceLastStop()
        {
            // Arrange
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);
            module.Stop();
            module.SetPin("", "Output1", 1);

            // Act
            module.Stop();

            // Assert
            CollectionAssert.AreEqual(new List<int> { 0, 1, 0 }, setValues, "Writing a pin should make the next Stop run.");
        }

        private static MobiFlightModule CreateConnectedModuleWithOutput(List<int> setValues)
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.IsNotNull(board, "Board not found.");

            var module = new MobiFlightModule("COM1", board)
            {
                Version = "1.0.0"
            };

            var connectedField = typeof(MobiFlightModule).GetField(
                "connected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(connectedField, "connected field should exist.");
            connectedField.SetValue(module, true);

            var delayField = typeof(MobiFlightModule).GetField(
                "StopDelayInMs",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(delayField, "StopDelayInMs field should exist.");
            delayField.SetValue(module, 0);

            var outputs = (Dictionary<string, MobiFlightOutput>)typeof(MobiFlightModule)
                .GetField("outputs", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(module);
            outputs.Add("Output1", new TestOutput { OnSet = setValues.Add });

            return module;
        }

        #endregion

        #region SetPin Tests

        [TestMethod()]
        public void SetPin_ShouldLogWarning_WhenOutputDoesNotExist()
        {
            // Arrange
            // Issue 3703: a name with a trailing space is a different device
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);

            // Act
            var result = module.SetPin("base", "Output1 ", 1);

            // Assert
            Assert.IsFalse(result);
            Assert.IsEmpty(setValues);
            _mockLogAppender.Verify(
                appender => appender.log(It.Is<string>(msg => msg.Contains("Output 'Output1 ' not found")), LogSeverity.Warn),
                Times.Once
            );
        }

        [TestMethod()]
        public void SetPin_ShouldLogWarningOnlyOnce_WhenSameValueIsSetRepeatedly()
        {
            // Arrange
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);

            // Act
            module.SetPin("base", "Missing", 1);
            module.SetPin("base", "Missing", 1);
            module.SetPin("base", "Missing", 1);

            // Assert
            _mockLogAppender.Verify(
                appender => appender.log(It.Is<string>(msg => msg.Contains("Output 'Missing' not found")), LogSeverity.Warn),
                Times.Once
            );
        }

        [TestMethod()]
        public void SetPin_ShouldNotLogWarning_WhenOutputExists()
        {
            // Arrange
            var setValues = new List<int>();
            var module = CreateConnectedModuleWithOutput(setValues);

            // Act
            var result = module.SetPin("base", "Output1", 1);

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.AreEqual(new List<int> { 1 }, setValues);
            _mockLogAppender.Verify(
                appender => appender.log(It.IsAny<string>(), LogSeverity.Warn),
                Times.Never
            );
        }

        #endregion

        #region Power Save Tests

        // CmdMessenger sends queued commands on a worker thread and combines
        // them into one write, so the tests assert on the written payload.
        private const int CommandQueueWaitMs = 100;

        private static string PowerSaveCommand(bool mode) =>
            $"{(int)MobiFlightModule.Command.SetPowerSavingMode},{(mode ? 1 : 0)};";

        [TestMethod()]
        public async System.Threading.Tasks.Task SetPowerSaveMode_ShouldSendOnOnlyOnce_WhenCalledRepeatedly()
        {
            // Arrange
            var transport = new ScriptedTransport();
            var module = CreateModuleWithTransport(transport);

            // Act
            module.SetPowerSaveMode(true);
            module.SetPowerSaveMode(true);
            module.SetPowerSaveMode(true);
            await System.Threading.Tasks.Task.Delay(CommandQueueWaitMs);

            // Assert
            Assert.AreEqual(PowerSaveCommand(true), transport.DataWritten, "Power save on is only sent when the mode changes.");
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task SetPowerSaveMode_ShouldAlwaysSendOff_BecauseItIsTheKeepAwakeHeartbeat()
        {
            // Arrange
            var transport = new ScriptedTransport();
            var module = CreateModuleWithTransport(transport);

            // Act
            module.SetPowerSaveMode(false);
            module.SetPowerSaveMode(false);
            await System.Threading.Tasks.Task.Delay(CommandQueueWaitMs);

            // Assert
            Assert.AreEqual(PowerSaveCommand(false) + PowerSaveCommand(false), transport.DataWritten, "Every power save off must reach the board to keep it awake.");
        }

        [TestMethod()]
        public async System.Threading.Tasks.Task SetPowerSaveMode_ShouldSendOnAgain_AfterPowerSaveWasTurnedOff()
        {
            // Arrange
            var transport = new ScriptedTransport();
            var module = CreateModuleWithTransport(transport);

            // Act
            module.SetPowerSaveMode(true);
            module.SetPowerSaveMode(false);
            module.SetPowerSaveMode(true);
            await System.Threading.Tasks.Task.Delay(CommandQueueWaitMs);

            // Assert
            Assert.AreEqual(PowerSaveCommand(true) + PowerSaveCommand(false) + PowerSaveCommand(true), transport.DataWritten, "Power save on after an off is a mode change and must be sent.");
        }

        #endregion

        #region GetInfo Tests

        // Reply the firmware sends for GetInfo: type, name, serial, version, core version.
        private static readonly string InfoReply =
            $"{(int)MobiFlightModule.Command.Info},MobiFlight Mega,Nano,SN-G5E-45E,3.1.4,3.1.4;";

        [TestMethod()]
        public void GetInfo_ShouldSendOneCommand_WhenBoardAnswersImmediately()
        {
            // Arrange
            var transport = new ScriptedTransport(InfoReply);
            var module = CreateModuleWithTransport(transport);

            // Act
            var info = module.GetInfo() as MobiFlightModuleInfo;

            // Assert
            Assert.AreEqual(1, transport.WriteCount, "An answered command should not be sent a second time.");
            Assert.AreEqual("3.1.4", info.Version, "Version should come from the reply.");
            Assert.AreEqual("SN-G5E-45E", info.Serial, "Serial should come from the reply.");
            Assert.AreEqual("Nano", info.Name, "Name should come from the reply.");
            Assert.IsTrue(module.HasMfFirmware(), "Module should be identified as running MobiFlight firmware.");
        }

        [TestMethod()]
        public void GetInfo_ShouldIdentifyBoard_WhenFirstInfoCommandTimesOut()
        {
            // Arrange
            // The board stays silent on the first GetInfo and answers the retry.
            var transport = new ScriptedTransport(null, InfoReply);
            var module = CreateModuleWithTransport(transport);
            module.GetInfoMaxAttempts = 2;

            // Act
            var info = module.GetInfo() as MobiFlightModuleInfo;

            // Assert
            Assert.AreEqual(2, transport.WriteCount, "The timed out command should be sent again.");
            Assert.AreEqual("3.1.4", info.Version, "Version should come from the retried reply.");
            Assert.AreEqual("SN-G5E-45E", info.Serial, "Serial should come from the retried reply.");
            Assert.AreEqual("Nano", info.Name, "Name should come from the retried reply.");
            Assert.IsTrue(module.HasMfFirmware(), "Module should be identified as running MobiFlight firmware.");
        }

        [TestMethod()]
        public void GetInfo_ShouldSendTwoCommandByDefault_WhenBoardNeverAnswers()
        {
            // Arrange
            // Issue 3321: Connect() flushes both ends, so a silent board is not asked again.
            var transport = new ScriptedTransport();
            var module = CreateModuleWithTransport(transport);

            // Act
            module.GetInfo();

            // Assert
            Assert.AreEqual(2, transport.WriteCount, "A silent board should be asked only twice by default.");
        }

        [TestMethod()]
        public void GetInfo_ShouldReportNoFirmware_WhenBoardNeverAnswers()
        {
            // Arrange
            // A port that matches a board by VID/PID but has no MobiFlight firmware never answers.
            var transport = new ScriptedTransport();
            var module = CreateModuleWithTransport(transport);

            // Act
            var info = module.GetInfo() as MobiFlightModuleInfo;

            // Assert
            Assert.AreEqual(module.GetInfoMaxAttempts, transport.WriteCount, "The command should be sent GetInfoMaxAttempts times and then given up on.");
            Assert.IsNull(info.Version, "No version should be reported without a reply.");
            Assert.IsFalse(module.HasMfFirmware(), "Module should not be identified as running MobiFlight firmware.");
        }

        #endregion

        #region LoadConfig Tests

        [TestMethod()]
        public void LoadConfig_ShouldNotThrow_WhenNotConnected()
        {
            // Arrange
            // Issue 3672: after a Pico is flashed from its drive letter, connecting to that port fails and Config is null.
            BoardDefinitions.LoadDefinitions();
            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            var module = new MobiFlightModule("G:\\", board);

            // Act
            module.LoadConfig();

            // Assert
            Assert.IsNull(module.Config);
            Assert.IsEmpty(module.GetConnectedDevices());
        }

        [TestMethod()]
        [DataRow(false, 2)]
        [DataRow(true, 4)]
        public void Config_ShouldLogErrorWithBoardNameAndPort_WhenBoardNeverSendsItsConfig(bool extraConnectionRetry, int expectedAttempts)
        {
            // Arrange
            // Issue 3681: the board answers GetInfo, so it is listed, but it stays silent on GetConfig.
            var transport = new ScriptedTransport(InfoReply);
            var module = CreateConnectedModuleWithTransport(transport, extraConnectionRetry);
            module.GetInfo();
            var writeCountBeforeConfig = transport.WriteCount;

            // Act
            var config = module.Config;

            // Assert
            Assert.AreEqual(expectedAttempts, transport.WriteCount - writeCountBeforeConfig, "All attempts should be used before falling back.");
            Assert.IsEmpty(config.Items);
            _mockLogAppender.Verify(
                appender => appender.log(It.Is<string>(msg => msg.Contains("Nano (COM1)") && msg.Contains("empty config")), LogSeverity.Error),
                Times.Once
            );
        }

        [TestMethod()]
        public void Config_ShouldNotLogError_WhenBoardAnswersTheRetry()
        {
            // Arrange
            var transport = new ScriptedTransport(InfoReply, null, ConfigReply);
            var module = CreateConnectedModuleWithTransport(transport, extraConnectionRetry: false);
            module.GetInfo();

            // Act
            var config = module.Config;

            // Assert
            Assert.HasCount(1, config.Items);
            Assert.AreEqual("LED", config.Items[0].Name);
            _mockLogAppender.Verify(
                appender => appender.log(It.IsAny<string>(), LogSeverity.Error),
                Times.Never
            );
        }

        // Reply the firmware sends for GetConfig: one output named LED on pin 13.
        private static readonly string ConfigReply = $"{(int)MobiFlightModule.Command.Info},3.13.LED:;";

        private static MobiFlightModule CreateConnectedModuleWithTransport(ITransport transport, bool extraConnectionRetry)
        {
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: false);
            module.Board.Connection.ExtraConnectionRetry = extraConnectionRetry;

            var connectedField = typeof(MobiFlightModule).GetField(
                "connected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(connectedField, "connected field should exist.");
            connectedField.SetValue(module, true);

            return module;
        }

        #endregion

        #region DTR Fallback Tests

        [TestMethod()]
        public void GetInfo_ShouldReconnectWithDtrBeforeSecondAttempt_WhenFallbackBoardWithoutDtrTimesOut()
        {
            // Arrange
            // Issue 3321: some CH340 Megas only answer when the port was opened with DTR on.
            var transport = new ScriptedTransport(null, InfoReply);
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: true);

            // Act
            var info = module.GetInfo() as MobiFlightModuleInfo;

            // Assert
            Assert.AreEqual(1, module.ReconnectCount, "The port should be reopened once.");
            Assert.IsTrue(module.DtrEnabledOnReconnect, "The port should be reopened with DTR on.");
            Assert.AreEqual(2, transport.WriteCount, "Reconnecting should not add an extra GetInfo attempt.");
            Assert.AreEqual("3.1.4", info.Version, "Version should come from the reply after reconnecting.");
            Assert.IsTrue(module.HasMfFirmware(), "Module should be identified as running MobiFlight firmware.");
        }

        [TestMethod()]
        public void GetInfo_ShouldStopTrying_WhenReconnectWithDtrFails()
        {
            // Arrange
            var transport = new ScriptedTransport(null, InfoReply);
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: true);
            module.ReconnectSucceeds = false;

            // Act
            var info = module.GetInfo() as MobiFlightModuleInfo;

            // Assert
            Assert.AreEqual(1, transport.WriteCount, "No GetInfo should be sent without a connection.");
            Assert.IsNull(info.Version, "No version should be reported without a reply.");
            Assert.IsFalse(module.HasMfFirmware(), "Module should not be identified as running MobiFlight firmware.");
        }

        [TestMethod()]
        public void GetInfo_ShouldKeepDtrOn_WhenBoardOnlyAnsweredAfterFallback()
        {
            // Arrange
            var transport = new ScriptedTransport(null, InfoReply);
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: true);

            // Act
            module.GetInfo();
            var clone = module.Clone() as MobiFlightModule;

            // Assert
            Assert.IsTrue(module.DtrEnabled, "Later connects should open the port with DTR on.");
            Assert.IsTrue(clone.DtrEnabled, "A clone should keep DTR on as well.");
        }

        [TestMethod()]
        public void GetInfo_ShouldNotReconnect_WhenFallbackBoardWithoutDtrAnswers()
        {
            // Arrange
            // The Rowsfire GD32 shares the CH340 VID/PID and must never see DTR, it answers the first attempt.
            var transport = new ScriptedTransport(InfoReply);
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: true);

            // Act
            module.GetInfo();

            // Assert
            Assert.AreEqual(0, module.ReconnectCount, "DTR must stay off for a board that answers.");
            Assert.IsFalse(module.DtrEnabled, "Later connects should still open the port without DTR.");
        }

        [TestMethod()]
        public void GetInfo_ShouldNotReconnect_WhenBoardWithoutFallbackNeverAnswers()
        {
            // Arrange
            var transport = new ScriptedTransport();
            var module = CreateDtrTestModule(transport, dtrEnable: false, dtrEnableFallback: false);

            // Act
            module.GetInfo();

            // Assert
            Assert.AreEqual(0, module.ReconnectCount, "DTR must stay off without DtrEnableFallback.");
            Assert.IsFalse(module.DtrEnabled, "Later connects should still open the port without DTR.");
        }

        [TestMethod()]
        public void GetInfo_ShouldNotReconnect_WhenBoardWithDtrNeverAnswers()
        {
            // Arrange
            var transport = new ScriptedTransport();
            var module = CreateDtrTestModule(transport, dtrEnable: true, dtrEnableFallback: true);

            // Act
            module.GetInfo();

            // Assert
            Assert.AreEqual(0, module.ReconnectCount, "A board opened with DTR has nothing to fall back to.");
        }

        [TestMethod()]
        public void DtrEnableFallback_ShouldBeSetOnlyForCh340MegaWithoutDtr()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();

            // Act
            var fallbackBoards = BoardDefinitions.Boards.Where(b => b.Connection.DtrEnableFallback).ToList();

            // Assert
            Assert.HasCount(1, fallbackBoards);
            Assert.IsFalse(fallbackBoards[0].Connection.DtrEnable, "The fallback only makes sense for a board opened without DTR.");
            Assert.Contains("^VID_1A86&PID_7523", fallbackBoards[0].HardwareIds);
        }

        #endregion

        #region GetInfo Test Helpers

        // Records reconnects instead of reopening a serial port, so the scripted CmdMessenger stays in place.
        private class ReconnectRecordingModule : MobiFlightModule
        {
            public int ReconnectCount { get; private set; }
            public bool DtrEnabledOnReconnect { get; private set; }
            public bool ReconnectSucceeds { get; set; } = true;

            public ReconnectRecordingModule(string port, Board board) : base(port, board) { }

            internal override bool Reconnect()
            {
                ReconnectCount++;
                DtrEnabledOnReconnect = DtrEnabled;
                return ReconnectSucceeds;
            }
        }

        // Builds a module for the real Mega definition whose CmdMessenger talks to the given transport.
        private static MobiFlightModule CreateModuleWithTransport(ITransport transport)
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.IsNotNull(board, "Board not found.");

            return AttachTransport(new MobiFlightModule("COM1", board), transport);
        }

        // Builds a module for a test board with the given DTR settings whose CmdMessenger talks to the given transport.
        private static ReconnectRecordingModule CreateDtrTestModule(ITransport transport, bool dtrEnable, bool dtrEnableFallback)
        {
            var board = new Board
            {
                Info = new Info { FriendlyName = "Test Mega", MobiFlightType = "MobiFlight Mega" },
                Connection = new Connection { DtrEnable = dtrEnable, DtrEnableFallback = dtrEnableFallback, MessageSize = 90 },
                HardwareIds = []
            };

            return AttachTransport(new ReconnectRecordingModule("COM1", board), transport);
        }

        private static T AttachTransport<T>(T module, ITransport transport) where T : MobiFlightModule
        {
            // A silent board would otherwise cost the full timeout per attempt.
            module.CommandTimeout = 50;
            module.GetInfoTimeout = 50;

            var cmdMessenger = new CmdMessenger(transport, BoardType.Bit16, ',', ';', '\\', module.Board.Connection.MessageSize);
            cmdMessenger.Connect();

            var messengerField = typeof(MobiFlightModule).GetField(
                "_cmdMessenger",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(messengerField, "_cmdMessenger field should exist.");
            messengerField.SetValue(module, cmdMessenger);

            return module;
        }

        #endregion

        #region GetControllerDevices Tests

        [TestMethod()]
        public void GetControllerDevices_ShouldKeepConfigOrder_WhenNamesAreNotAlphabetical()
        {
            // Arrange
            var module = CreateModuleWithDevices(
                new Firmware.Output() { Name = "Gear LED", Pin = "2" },
                new Firmware.Button() { Name = "AP Button", Pin = "3" },
                new Firmware.Output() { Name = "Flaps LED", Pin = "4" });

            // Act
            var names = module.GetControllerDevices().Select(device => device.Name).ToList();

            // Assert
            CollectionAssert.AreEqual(
                new List<string> { "Gear LED", "AP Button", "Flaps LED" },
                names,
                "Devices should come in config order; display order is up to the UI.");
        }

        // Issue 3519: sorting the names as text put "Panel:10" before "Panel:2".
        [TestMethod()]
        [DataRow(DeviceType.InputShiftRegister)]
        [DataRow(DeviceType.InputMultiplexer)]
        public void GetControllerDevices_ShouldListPinsInNumericOrder_WhenDeviceHasMoreThanTenPins(DeviceType deviceType)
        {
            // Arrange
            Firmware.BaseDevice device = deviceType == DeviceType.InputShiftRegister
                ? new Firmware.InputShiftRegister() { Name = "Panel", NumModules = "2" }
                : new Firmware.InputMultiplexer() { Name = "Panel", NumBytes = "2" };
            var module = CreateModuleWithDevices(device);
            var expected = Enumerable.Range(0, 16).Select(pin => $"Panel:{pin}").ToList();

            // Act
            var names = module.GetControllerDevices().Select(d => d.Name).ToList();

            // Assert
            CollectionAssert.AreEqual(expected, names, "Pins should be listed 0, 1, 2 ... 15.");
        }

        // Builds an unconnected module whose config holds the given devices in the given order.
        private static MobiFlightModule CreateModuleWithDevices(params Firmware.BaseDevice[] devices)
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.IsNotNull(board, "Board not found.");

            var module = new MobiFlightModule("COM1", board);
            module.Config = new Firmware.Config();
            module.Config.Items.AddRange(devices);

            return module;
        }

        #endregion

        /// <summary>
        /// Test double that records when Stop() reaches it without sending commands.
        /// </summary>
        private class TestOutput : MobiFlightOutput
        {
            public Action<int> OnSet { get; set; }

            public override void Set(int value)
            {
                OnSet?.Invoke(value);
            }
        }

        /// <summary>
        /// Test double for the serial port. Each command written to it is answered with the next
        /// scripted reply; a null reply keeps the board silent so the command runs into its timeout.
        /// </summary>
        private class ScriptedTransport : ITransport
        {
            private readonly Queue<string> _replies;
            private string _pending = string.Empty;

            public int WriteCount { get; private set; }

            public string DataWritten { get; private set; } = string.Empty;

            public event EventHandler DataReceived;

            public ScriptedTransport(params string[] replies)
            {
                _replies = new Queue<string>(replies);
            }

            public bool Connect()
            {
                return true;
            }

            public bool Disconnect()
            {
                return true;
            }

            public bool IsConnected()
            {
                return true;
            }

            public void Dispose()
            {
            }

            public byte[] Read()
            {
                var data = Encoding.UTF8.GetBytes(_pending);
                _pending = string.Empty;
                return data;
            }

            public void Write(byte[] buffer)
            {
                WriteCount++;
                DataWritten += Encoding.UTF8.GetString(buffer);

                var reply = _replies.Count > 0 ? _replies.Dequeue() : null;
                if (reply == null) return;

                _pending = reply;
                // Deliver right away. CmdMessenger has already registered which reply it is
                // waiting for before it writes, so the test does not depend on thread scheduling.
                DataReceived?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}