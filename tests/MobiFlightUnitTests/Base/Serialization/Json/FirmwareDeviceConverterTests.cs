using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.Firmware;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.Base.Serialization.Json.Tests
{
    [TestClass]
    public class FirmwareDeviceConverterTests
    {
        /// <summary>
        /// Sends the devices to the frontend and back, like editing and applying a device configuration
        /// </summary>
        private static List<BaseDevice> SendToFrontendAndBack(List<BaseDevice> devices)
        {
            var json = JsonConvert.SerializeObject(
                new { action = "uploadDeviceConfiguration", serial = "SN-1", devices },
                new StringEnumConverter());
            return JsonConvert.DeserializeObject<CommandControllerAction>(json).Devices;
        }

        [TestMethod]
        public void ReadJson_ShouldKeepAllSettings_ForEveryDeviceType()
        {
            // Arrange
            var selector = new MultiplexerDriver { PinSx = ["45", "46", "47", "48"] };
            var devices = new List<BaseDevice>
            {
                new Button { Name = "Battery master", Pin = "22" },
                new Encoder { Name = "Heading knob", PinLeft = "31", PinRight = "30", EncoderType = "1" },
                new AnalogInput { Name = "Dimmer", Pin = "54", Sensitivity = "7" },
                new InputShiftRegister { Name = "Overhead switches", LatchPin = "4", ClockPin = "5", DataPin = "6", NumModules = "3" },
                new InputMultiplexer(selector) { Name = "Switches", DataPin = "44", NumBytes = "1" },
                new Output { Name = "Gear down LED", Pin = "8" },
                new LedModule { Name = "Altitude", ModelType = "253", DinPin = "9", ClsPin = "10", ClkPin = "11", Brightness = 9, NumModules = "2" },
                new Stepper { Name = "Flaps gauge", Pin1 = "23", Pin2 = "24", Pin3 = "25", Pin4 = "26", BtnPin = "27", Mode = 1, Backlash = 3, Deactivate = true, Profile = 2 },
                new Servo { Name = "Trim gauge", DataPin = "12" },
                new LcdDisplay { Name = "Altimeter display", Address = 63, Cols = 20, Lines = 4 },
                new ShiftRegister { Name = "Annunciators", LatchPin = "28", ClockPin = "29", DataPin = "32", NumModules = "2" },
                new CustomDevice { Name = "Radio", CustomType = "MOBIFLIGHT_GENERICI2C", ConfiguredPins = ["20", "21"], Config = "39" }
            };

            // Act
            var result = SendToFrontendAndBack(devices);

            // Assert
            CollectionAssert.AreEqual(
                devices.Select(device => device.ToInternal()).ToArray(),
                result.Select(device => device.ToInternal()).ToArray());
        }

        [TestMethod]
        public void ReadJson_ShouldReadAnEmptyList()
        {
            // Act & Assert
            Assert.IsEmpty(SendToFrontendAndBack([]));
        }

        [TestMethod]
        [DataRow("Toaster")]
        [DataRow("Config")]
        public void ReadJson_ShouldThrow_WhenTheTypeIsNoDevice(string type)
        {
            // Arrange
            var json = $"{{ \"devices\": [{{ \"Type\": \"{type}\", \"Name\": \"Battery master\" }}] }}";

            // Act & Assert
            Assert.ThrowsExactly<NotSupportedException>(() => JsonConvert.DeserializeObject<CommandControllerAction>(json));
        }
    }
}
