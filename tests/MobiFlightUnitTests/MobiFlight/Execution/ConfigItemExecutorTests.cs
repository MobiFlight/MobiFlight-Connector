using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.Execution;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.Modifier;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using Moq.Protected;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Xml;

namespace MobiFlight.Tests
{
    [TestClass]
    public class ConfigItemExecutorTests
    {
        private Mock<ArcazeCache> mockArcazeCache;
        private Mock<FSUIPCCacheInterface> mockFsuipcCache;
        private Mock<SimConnectCacheInterface> mockSimConnectCache;
        private Mock<XplaneCacheInterface> mockXplaneCache;
        private Mock<MobiFlightCacheInterface> mockMobiFlightCache;
        private Mock<ProSimCacheInterface> mockProSimCache;
        private Mock<JoystickManager> mockJoystickManager;
        private Mock<MidiBoardManager> mockMidiBoardManager;
        private Mock<InputActionExecutionCache> mockInputActionExecutionCache;
        private List<IConfigItem> configItems;
        private OutputConfigItem configItemInTestMode;
        private ConfigItemExecutor executor;

        [TestInitialize]
        public void Setup()
        {
            mockArcazeCache = new Mock<ArcazeCache>();
            mockFsuipcCache = new Mock<FSUIPCCacheInterface>();
            mockSimConnectCache = new Mock<SimConnectCacheInterface>();
            mockXplaneCache = new Mock<XplaneCacheInterface>();
            mockMobiFlightCache = new Mock<MobiFlightCacheInterface>();
            mockProSimCache = new Mock<ProSimCacheInterface>();
            mockJoystickManager = new Mock<JoystickManager>();
            mockMidiBoardManager = new Mock<MidiBoardManager>();
            mockInputActionExecutionCache = new Mock<InputActionExecutionCache>();
            configItems = new List<IConfigItem>();
            configItemInTestMode = new OutputConfigItem();

            executor = new ConfigItemExecutor(
                configItems,
#if ARCAZE
                mockArcazeCache.Object,
#endif
                mockFsuipcCache.Object,
                mockSimConnectCache.Object,
                mockXplaneCache.Object,
                mockMobiFlightCache.Object,
                mockProSimCache.Object,
                mockJoystickManager.Object,
                mockMidiBoardManager.Object,
                mockInputActionExecutionCache.Object,
                configItemInTestMode
            );
        }

        [TestMethod]
        public void Execute_ShouldNotExecute_WhenConfigItemIsInactive()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = false };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.IsEmpty(updatedValues);
        }

        [TestMethod]
        public void Execute_ShouldExecute_WhenConfigItemIsInactiveAndTested()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Active = false,
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 2 }
            };
            cfg.Modifiers.Items.Add(new Transformation() { Active = true, Expression = "$*10" });
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues, isTest: true);

            // Assert
            Assert.AreEqual("2", cfg.RawValue, "RawValue should be the test value");
            Assert.AreEqual("20", cfg.Value, "The modifier should have been applied to the test value");
        }

        [TestMethod]
        public void Execute_ShouldExecute_WhenNoSourceIsSet()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = true };
            cfg.Modifiers.Items.Add(new Transformation() { Active = true, Expression = "123" });

            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.AreEqual(new ConnectorValue().ToString(), cfg.RawValue, "RawValue should be the default ConnectorValue");
            Assert.AreEqual("123", cfg.Value, "The modifier should have set it to 123");
            Assert.IsFalse(cfg.Status.ContainsKey(ConfigItemStatusType.Source), "There should not be the error status for an empty source");
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenFsuipcNotConnected()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = true, Source = new FsuipcSource() };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockFsuipcCache.Setup(c => c.IsConnected()).Returns(false);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("FSUIPC_NOT_AVAILABLE", cfg.Status[ConfigItemStatusType.Source]);

            // Arrange
            mockFsuipcCache.Setup(c => c.IsConnected()).Returns(true);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            // verify that are status is cleared
            Assert.HasCount(1, updatedValues);
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenSimConnectNotConnected()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = true, Source = new SimConnectSource() };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockSimConnectCache.Setup(c => c.IsConnected()).Returns(false);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("SIMCONNECT_NOT_AVAILABLE", cfg.Status[ConfigItemStatusType.Source]);

            // Arrange
            mockSimConnectCache.Setup(c => c.IsConnected()).Returns(true);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            // verify that are status is cleared
            Assert.HasCount(1, updatedValues);
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenXplaneNotConnected()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = true, Source = new XplaneSource() };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockXplaneCache.Setup(c => c.IsConnected()).Returns(false);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.AreEqual("XPLANE_NOT_AVAILABLE", cfg.Status[ConfigItemStatusType.Source]);

            // Arrange
            mockXplaneCache.Setup(c => c.IsConnected()).Returns(true);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            // verify that are status is cleared
            Assert.HasCount(1, updatedValues);
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenProSimNotConnected()
        {
            // Arrange
            var proSimSource = new ProSimSource
            {
                ProSimDataRef = new ProSimDataRef { Path = "test/dataref" }
            };
            var cfg = new OutputConfigItem { Active = true, Source = proSimSource };

            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockProSimCache.Setup(c => c.IsConnected()).Returns(false);
            mockProSimCache.Setup(c => c.readDataref(It.IsAny<string>())).Returns(0.0);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("PROSIM_NOT_AVAILABLE", cfg.Status[ConfigItemStatusType.Source]);

            // Arrange
            mockProSimCache.Setup(c => c.IsConnected()).Returns(true);
            mockProSimCache.Setup(c => c.readDataref(It.IsAny<string>())).Returns(0.0);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            // verify that are status is cleared
            Assert.HasCount(1, updatedValues);
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenModifierHasIssue()
        {
            // Arrange
            var variable = new MobiFlightVariable() { Number = 1, Text = "Test" };
            var cfg = new OutputConfigItem
            {
                Active = true,
                Source = new VariableSource()
                {
                    MobiFlightVariable = variable
                }
            };
            cfg.Modifiers.Items.Add(new Transformation() { Active = true, Expression = "$+_1" });
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockMobiFlightCache.Setup(m => m.GetMobiFlightVariable(It.IsAny<string>())).Returns(variable);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.Contains("error occurred on parsing your value formula", cfg.Status[ConfigItemStatusType.Modifier]);

            cfg.Modifiers.Items.Clear();
            cfg.Modifiers.Items.Add(new Transformation() { Active = true, Expression = "$+1" });
            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsStepper()
        {
            // Arrange
            var stopValue = 0;
            var stepperAddress = "1";
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController(rawSerial),
                Device = new OutputConfig.Stepper { Address = stepperAddress, Name = "Stepper", TestValue = 100 }
            };

            // Act
            executor.ExecuteTestOff(cfg);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetStepper(serial, stepperAddress, stopValue.ToString(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<short>(), It.IsAny<short>()), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendValueToServo()
        {
            var testValue = new ConnectorValue() { type = FSUIPCOffsetType.Integer, Float64 = 100 };
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.Servo { Min = "0", Address = "1", Max = "180", MaxRotationPercent = "100", Name = "TestServo" },
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = testValue;

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetServo(It.IsAny<string>(), It.IsAny<string>(), "100", 0, It.IsAny<int>(), It.IsAny<byte>()), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsServo()
        {
            // Arrange
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController("Test / SN-123"), Device = new OutputConfig.Servo { Min = "0", Address = "1", Max = "180", MaxRotationPercent = "100", Name = "TestServo" } };

            // Act
            executor.ExecuteTestOff(cfg);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetServo(It.IsAny<string>(), It.IsAny<string>(), "0", 0, It.IsAny<int>(), It.IsAny<byte>()), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendValueToCustomDevice()
        {
            // Arrange
            var testValue = new ConnectorValue() { type = FSUIPCOffsetType.Integer, Float64 = 100 };
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var name = "TestCustomDevice";
            var msgType = 1;
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController(rawSerial), Device = new OutputConfig.CustomDevice { CustomName = name, MessageType = msgType } };
            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = testValue;

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            // Assert
            mockMobiFlightCache.Verify(m => m.Set(serial, It.IsAny<OutputConfig.CustomDevice>(), "100"), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsCustomDevice()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var name = "TestCustomDevice";
            var msgType = 1;
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController(rawSerial), Device = new OutputConfig.CustomDevice { CustomName = name, MessageType = msgType } };
            // Act
            executor.ExecuteTestOff(cfg);
            // Assert
            mockMobiFlightCache.Verify(m => m.Set(serial, It.IsAny<OutputConfig.CustomDevice>(), "0"), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsOutput()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var name = "TestOutput";
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController(rawSerial), Device = new OutputConfig.Output { Pin = name, PwmMode = false } };
            // Act
            executor.ExecuteTestOff(cfg);
            // Assert
            mockMobiFlightCache.Verify(m => m.SetValue(serial, name, "0"), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSetEveryPin_WhenJoystickOutputHasMultiplePins()
        {
            // Arrange
            var joystick = new Mock<Joystick>(null, new JoystickDefinition() { InstanceName = "Joystick X" });
            mockJoystickManager.Setup(m => m.GetJoystickBySerial("JS-123")).Returns(joystick.Object);
            var cfg = new OutputConfigItem
            {
                Controller = new Controller { Name = "Joystick X", Serial = "JS-123" },
                Device = new OutputConfig.Output { Pin = "LED A|LED B" }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            joystick.Protected().Verify("OnSetOutputDeviceState", Times.Once(), "LED A", (byte)1);
            joystick.Protected().Verify("OnSetOutputDeviceState", Times.Once(), "LED B", (byte)1);
            joystick.Verify(j => j.UpdateOutputDeviceStates(), Times.Once());
        }

        [TestMethod]
        public void Execute_ShouldSetEveryPin_WhenMobiFlightOutputHasMultiplePins()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController(rawSerial),
                Device = new OutputConfig.Output { Pin = "LED A|LED B", PwmMode = false, Brightness = 255 }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetValue(serial, "LED A", "255"), Times.Once);
            mockMobiFlightCache.Verify(m => m.SetValue(serial, "LED B", "255"), Times.Once);
        }

#if ARCAZE
        [TestMethod]
        public void Execute_ShouldSetEveryPin_WhenArcazeOutputHasMultiplePins()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = new Controller { Name = "Arcaze v5.54", Serial = "0123456789AB" },
                Device = new OutputConfig.Output { Pin = "A01|C05", Brightness = 255 }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockArcazeCache.Verify(m => m.setValue("0123456789AB", "A01", "255"), Times.Once);
            mockArcazeCache.Verify(m => m.setValue("0123456789AB", "C05", "255"), Times.Once);
        }
#endif

        [TestMethod]
        public void Execute_ShouldSetEveryPin_WhenMidiBoardOutputHasMultiplePins()
        {
            // Arrange
            var midiBoard = new Mock<MidiBoard>(null, null, "MIDI Controller", new MidiBoardDefinition() { InstanceName = "MIDI Controller" });
            mockMidiBoardManager.Setup(m => m.GetMidiBoardBySerial("MI-123")).Returns(midiBoard.Object);
            var cfg = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "Note 1|Note 2" }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            midiBoard.Verify(m => m.SetOutputDeviceState("Note 1", 1), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceState("Note 2", 1), Times.Once());
        }

        [TestMethod]
        public void Execute_ShouldForwardRawValue_WhenMidiBoardOutputUsesPwmMode()
        {
            // Arrange
            var midiBoard = new Mock<MidiBoard>(null, null, "MIDI Controller", new MidiBoardDefinition() { InstanceName = "MIDI Controller" });
            mockMidiBoardManager.Setup(m => m.GetMidiBoardBySerial("MI-123")).Returns(midiBoard.Object);

            var cfgPwm = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 38 }
            };
            var cfgNeg = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = -5 }
            };
            var cfgBinary = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Button 1", PwmMode = false },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 38 }
            };

            // Act
            executor.Execute(cfgPwm, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            executor.Execute(cfgNeg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            executor.Execute(cfgBinary, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", 38), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", 0), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceState("LED Button 1", 1), Times.Once());
        }

        [TestMethod]
        public void Execute_ShouldRoundFloatAndIgnoreInvalid_WhenMidiBoardOutputUsesPwmMode()
        {
            // Arrange
            var midiBoard = new Mock<MidiBoard>(null, null, "MIDI Controller", new MidiBoardDefinition() { InstanceName = "MIDI Controller" });
            mockMidiBoardManager.Setup(m => m.GetMidiBoardBySerial("MI-123")).Returns(midiBoard.Object);

            var cfgRoundDown = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "22.4" }
            };
            var cfgRoundUp = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "22.6" }
            };
            var cfgInvalid = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "NaN" }
            };
            var cfgHuge = new OutputConfigItem
            {
                Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "1e12" }
            };

            // Act
            executor.Execute(cfgRoundDown, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            executor.Execute(cfgRoundUp, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            executor.Execute(cfgInvalid, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            executor.Execute(cfgHuge, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", 22), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", 23), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", byte.MaxValue), Times.Once());
            midiBoard.Verify(m => m.SetOutputDeviceValue(It.IsAny<string>(), 1), Times.Never());
        }

        [TestMethod]
        public void Execute_MidiBoardOutput_ParsesInvariantDecimalAcrossCultures()
        {
            var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
            var midiBoard = new Mock<MidiBoard>(null, null, "MIDI Controller", new MidiBoardDefinition() { InstanceName = "MIDI Controller" });
            mockMidiBoardManager.Setup(m => m.GetMidiBoardBySerial("MI-123")).Returns(midiBoard.Object);

            try
            {
                foreach (var cultureName in new[] { "fr-FR", "de-DE", "en-US" })
                {
                    System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(cultureName);
                    var cfgStr = new OutputConfigItem
                    {
                        Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                        Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                        TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "38.6" }
                    };
                    var cfgFloat = new OutputConfigItem
                    {
                        Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                        Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                        TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 38.6 }
                    };
                    executor.Execute(cfgStr, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
                    executor.Execute(cfgFloat, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
                }

                var cfgInf = new OutputConfigItem
                {
                    Controller = new Controller { Name = "MIDI Controller", Serial = "MI-123" },
                    Device = new OutputConfig.Output { Pin = "LED Ring Encoder 1", PwmMode = true },
                    TestValue = new ConnectorValue { type = FSUIPCOffsetType.String, String = "Infinity" }
                };
                executor.Execute(cfgInf, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

                midiBoard.Verify(m => m.SetOutputDeviceValue("LED Ring Encoder 1", 39), Times.Exactly(6));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestMethod]
        public void Execute_ShouldSendValueToLcdDisplay_WhenDeviceTypeIsDeprecated()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var name = "TestOutput";
            var address = "0x27";
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController("Test / SN-123"), Device = new OutputConfig.LcdDisplay { Name = name, Address = address } };
            var testValue = new ConnectorValue() { type = FSUIPCOffsetType.String, String = "Test" };
            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = testValue;

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);
            // Assert
            mockMobiFlightCache.Verify(m => m.SetLcdDisplay(serial, It.IsAny<OutputConfig.LcdDisplay>(), testValue.String, It.IsAny<List<ConfigRefValue>>()), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsLcdDisplayDeprecatedType()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var name = "TestOutput";
            var address = "0x27";
            var expectedEmptyLine = new string(' ', 20 * 4);
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController("Test / SN-123"), Device = new OutputConfig.LcdDisplay { Name = name, Address = address } };
            // Act
            executor.ExecuteTestOff(cfg);
            // Assert
            mockMobiFlightCache.Verify(m => m.SetLcdDisplay(serial, It.IsAny<OutputConfig.LcdDisplay>(), expectedEmptyLine, It.IsAny<List<ConfigRefValue>>()), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsOutputShiftRegister()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var pin = "0|2";
            var cfg = new OutputConfigItem { Controller = SerialNumber.CreateController(rawSerial), Device = new OutputConfig.ShiftRegister { Address = "Shifter01", PWM = false, Pin = pin } };
            // Act
            executor.ExecuteTestOff(cfg);
            // Assert
            mockMobiFlightCache.Verify(m => m.SetShiftRegisterOutput(serial, "Shifter01", pin, "0"), Times.Once);
        }

        [TestMethod]
        public void ExecuteTestOff_ShouldExecuteDisplay_WhenDeviceTypeIsLedModule()
        {
            // Arrange
            var rawSerial = "Test / SN-123";
            var serial = SerialNumber.ExtractSerial(rawSerial);
            var address = "1";
            var stopValue = "        ";

            var cfg = new OutputConfigItem { 
                Controller = SerialNumber.CreateController(rawSerial), 
                Device = new OutputConfig.LedModule { DisplayLedAddress = address } 
            };

            // Act
            executor.ExecuteTestOff(cfg);
            
            // Assert
            mockMobiFlightCache.Verify(m => m.SetDisplay(serial, address, It.IsAny<byte>(), It.IsAny<List<string>>(), It.IsAny<List<string>>(), stopValue, It.IsAny<bool>()), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendOnValue_WhenOutputIsNotPwmAndValueIsNot0()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.Output
                {
                    PwmMode = false,
                    Pin = "1",
                }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue() { type = FSUIPCOffsetType.Float, Float64 = 0.15f };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetValue("SN-123", "1", "255"), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendValue_WhenOutputIsPwm()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.Output
                {
                    PwmMode = true,
                    Pin = "1",
                }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue() { type = FSUIPCOffsetType.Float, Float64 = 0.15 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetValue("SN-123", "1", "0.15"), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendOnValue_WhenShiftRegisterIsNotPwmAndValueIsNot0()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.ShiftRegister
                {
                    Address = "Shifter01",
                    PWM = false,
                    Pin = "1",
                }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue() { type = FSUIPCOffsetType.Float, Float64 = 0.15f };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetShiftRegisterOutput("SN-123", "Shifter01", "1", "255"), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSendValue_WhenShiftRegisterIsPwm()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.ShiftRegister
                {
                    Address = "Shifter01",
                    PWM = true,
                    Pin = "1",
                }
            };

            // the test value is the simplest way to hand Execute a value, without a sim connection
            cfg.TestValue = new ConnectorValue() { type = FSUIPCOffsetType.Float, Float64 = 0.15 };

            // Act
            executor.Execute(cfg, new ConcurrentDictionary<string, IConfigItem>(), isTest: true);

            // Assert
            mockMobiFlightCache.Verify(m => m.SetShiftRegisterOutput("SN-123", "Shifter01", "1", "0.15"), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldReportMissingConfigRef_WhenReferencedConfigItemWasDeleted()
        {
            // Arrange
            var cfg = new OutputConfigItem { Active = true };
            cfg.ConfigRefs.Add(new ConfigRef { Active = true, Ref = "deleted-guid", Placeholder = "#" });
            configItems.Add(cfg);
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("Missing", cfg.Status[ConfigItemStatusType.ConfigRef]);
            Assert.HasCount(1, updatedValues);
        }

        [TestMethod]
        public void Execute_ShouldHandleConfigPreconditionCorrectly_WhereConfigReferenceExists()
        {
            // Arrange
            var config = new OutputConfigItem { Active = true, Preconditions = new PreconditionList(), Value = "100" };
            configItems.Add(config);

            var precondition = new Precondition() { Type = "config", Ref = config.GUID, Value = "90", Operand = "=" };
            var preconditionList = new PreconditionList();
            preconditionList.Add(precondition);

            var cfg = new OutputConfigItem { Active = true, Preconditions = preconditionList };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.AreEqual("not satisfied", cfg.Status[ConfigItemStatusType.Precondition]);
            precondition.Value = "100";

            // Act
            updatedValues.Clear();
            executor.Execute(cfg, updatedValues);
            // Assert
            Assert.HasCount(1, updatedValues);
            Assert.IsFalse(cfg.Status.ContainsKey(ConfigItemStatusType.Precondition));
        }

        [TestMethod]
        public void Execute_ShouldHandleConfigPreconditionCorrectly_WhereConfigReferenceNotExists()
        {
            // Arrange
            var config = new OutputConfigItem { Active = true, Preconditions = new PreconditionList(), Value = "100" };
            configItems.Add(config);

            // create another config with different GUID
            config = new OutputConfigItem { Active = true, Preconditions = new PreconditionList(), Value = "100" };

            var precondition = new Precondition() { Type = "config", Ref = config.GUID, Value = "90", Operand = "=" };
            var preconditionList = new PreconditionList();
            preconditionList.Add(precondition);

            var cfg = new OutputConfigItem { Active = true, Preconditions = preconditionList };
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            try
            {
                executor.Execute(cfg, updatedValues);
            }
            catch (Exception e)
            {
                Assert.AreEqual("Config reference not found", e.Message);
            }
        }

        [TestMethod]
        [DataRow("something", 1)]
        [DataRow("0", 0)]
        [DataRow("0.0", 0)]
        [DataRow("-3", -3)]
        [DataRow("-3.5", -3)]
        [DataRow("22", 22)]
        [DataRow("4.22223", 4)]
        [DataRow("-500.8", -500)]
        [DataRow("40,8", 408)]
        [DataRow("10000.00", 10000)]
        public void ExecuteDisplay_ParseValue_ParseDifferentInputStringValues(
            string inputValue,
            int expectedValue)
        {
            // Arrange

            // Act
            var actualValue = ConfigItemExecutor.ParseValue(inputValue);

            // Assert
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void Execute_ShouldNotThrowException_WhenExecuteDisplayFails()
        {
            // Arrange
            var variable = new MobiFlightVariable() { Name = "TestVar", Number = 100 };
            var cfg = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Test Config with Error",
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.Output { Pin = "1" },
                Source = new VariableSource() { MobiFlightVariable = variable }
            };

            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Mock the variable source to return a value
            mockMobiFlightCache.Setup(m => m.GetMobiFlightVariable(It.IsAny<string>())).Returns(variable);

            // Mock an error during SetValue execution
            mockMobiFlightCache
                .Setup(m => m.SetValue(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .Throws(new Exception("Test exception during execution"));

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.IsTrue(cfg.Status.ContainsKey(ConfigItemStatusType.Device), "Config item should have device error status");
            Assert.AreEqual("ExecutionError", cfg.Status[ConfigItemStatusType.Device], "Error status should indicate execution error");
            Assert.IsTrue(updatedValues.ContainsKey(cfg.GUID), "Config item should be added to updated values");
        }

        [TestMethod]
        public void Execute_ShouldNotThrowException_WhenControllerIsNullAndInputAction()
        {
            // Arrange
            var variable = new MobiFlightVariable() { Name = "TestVar", Number = 100, Expression = "@ * 2" };
            // Mock the variable source to return a value
            mockMobiFlightCache.Setup(m => m.GetMobiFlightVariable(It.IsAny<string>())).Returns(variable);

            var cfg = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Test Config without Controller",
                Controller = null,
                Source = new VariableSource() { MobiFlightVariable = variable },
                AnalogInputConfig = new AnalogInputConfig
                {
                    onChange = new VariableInputAction { Variable = variable }
                }
            };

            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.HasCount(0, cfg.Status.Keys, "Config should not have any errors");
        }

        [TestMethod]
        public void Execute_ShouldPassFloatValueToInputAction()
        {
            // Arrange
            var variable = new MobiFlightVariable()
            {
                Name = "TestVar",
                Number = 12.5
            };

            mockMobiFlightCache
                .Setup(m => m.GetMobiFlightVariable(It.IsAny<string>()))
                .Returns(variable);

            var action = new TrackingInputAction();

            var cfg = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Controller = null,
                Source = new VariableSource()
                {
                    MobiFlightVariable = variable
                },
                AnalogInputConfig = new AnalogInputConfig()
                {
                    onChange = action
                }
            };

            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.IsNotNull(action.LastArgs);
            Assert.AreEqual(12.5, action.LastArgs.Value);
            Assert.IsNull(action.LastArgs.StrValue);
        }
        private class TrackingInputAction : InputAction
        {
            public InputEventArgs LastArgs { get; private set; }

            public override object Clone()
            {
                return new TrackingInputAction();
            }

            public override void ReadXml(XmlReader reader)
            {
            }

            public override void WriteXml(XmlWriter writer)
            {
            }

            public override void execute(
                CacheCollection cacheCollection,
                InputEventArgs e,
                List<ConfigRefValue> configRefs)
            {
                LastArgs = (InputEventArgs)e.Clone();
            }
        }
    }

}