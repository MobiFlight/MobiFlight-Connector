using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Joysticks.Cdu.Tests.Mocks;

namespace MobiFlight.Joysticks.Tests
{
    [TestClass()]
    public class HidControllerFactoryTests
    {
        [TestMethod()]
        public void CanCreateTest()
        {
            var canCreateFcuCube = HidControllerFactory.CanCreate("FCU Cube");
            Assert.IsTrue(canCreateFcuCube);
            var canCreateUnknown = HidControllerFactory.CanCreate("Unknown Device");
            Assert.IsFalse(canCreateUnknown);

            var canCreateWithWhitespace = HidControllerFactory.CanCreate("  FCU Cube  ");
            Assert.IsTrue(canCreateWithWhitespace);

            var canCreateEmptyString = HidControllerFactory.CanCreate("");
            Assert.IsFalse(canCreateEmptyString);

            var canCreateNullString = HidControllerFactory.CanCreate(null);
            Assert.IsFalse(canCreateNullString);
        }

        [TestMethod]
        public void CanCreate_SwitchPanelInstanceName_ReturnsTrue()
        {
            Assert.IsTrue(HidControllerFactory.CanCreate("Logitech Switch Panel"));
        }

        // Logitech panels report no USB serial (confirmed for the Multi Panel), so JoystickManager
        // passes null and the controller must fall back to its static identity.
        [TestMethod]
        [DataRow("Logitech Switch Panel", typeof(Logitech.SwitchPanel), "JS-LOGITECH-SWITCH-PANEL-1234-ABCD-12345678")]
        [DataRow("Logitech Radio Panel", typeof(Logitech.RadioPanel), "JS-LOGITECH-RADIO-PANEL-06A3-0D05")]
        [DataRow("Logitech Multi Panel", typeof(Logitech.MultiPanel), "JS-LOGITECH-MULTI-PANEL-1234-ABCD-12345678")]
        public void Create_ShouldUseFallbackSerial_WhenLogitechPanelHasNoSerial(string instanceName, Type expectedType, string expectedSerial)
        {
            // Arrange
            var definition = new JoystickDefinition { InstanceName = instanceName };

            // Act
            var controller = HidControllerFactory.Create(null, definition, new FakeCduWebsocketHub());

            // Assert
            Assert.IsInstanceOfType(controller, expectedType);
            Assert.AreEqual(instanceName, controller.Name);
            Assert.AreEqual(expectedSerial, controller.Serial);
        }

        [TestMethod]
        public void CanCreate_MozaFcdDisplayInstanceName_ReturnsTrue()
        {
            Assert.IsTrue(HidControllerFactory.CanCreate("MOZA MA3F MFCD Display"));
        }

        [TestMethod]
        public void Create_MozaFcdDisplayDefinition_ReturnsMozaMcdu()
        {
            var definition = new JoystickDefinition
            {
                InstanceName = "MOZA MA3F MFCD Display"
            };

            var controller = HidControllerFactory.Create("SN0001", definition, new FakeCduWebsocketHub());

            Assert.IsInstanceOfType(controller, typeof(Moza.MozaMcdu));
        }

        [TestMethod]
        public void CanCreate_MozaBoeingCduInstanceName_ReturnsTrue()
        {
            Assert.IsTrue(HidControllerFactory.CanCreate("MOZA MB7F MFCD Display"));
        }

        [TestMethod]
        public void Create_MozaBoeingCduDefinition_ReturnsMozaMcdu()
        {
            var definition = new JoystickDefinition
            {
                InstanceName = "MOZA MB7F MFCD Display"
            };

            var controller = HidControllerFactory.Create("SN0001", definition, new FakeCduWebsocketHub());

            Assert.IsInstanceOfType(controller, typeof(Moza.MozaMcdu));
        }

        #region Serial forwarding

        // Issue 3669: each MOZA controller selects its own HID device and CDC port by serial,
        // so every factory branch must forward the serial instead of dropping it.
        [TestMethod]
        [DataRow("MOZA MA3F MFCD Display")]
        [DataRow("MOZA MB7F MFCD Display")]
        [DataRow("MOZA MGX1000 Instrument Panel")]
        public void Create_ShouldForwardSerialToController_WhenSameModelIsCreatedWithDifferentSerials(string instanceName)
        {
            // Arrange
            var definition = new JoystickDefinition { InstanceName = instanceName };
            var hub = new FakeCduWebsocketHub();

            // Act
            var first = HidControllerFactory.Create("SN0001", definition, hub);
            var second = HidControllerFactory.Create("SN0002", definition, hub);

            // Assert
            Assert.AreEqual("JS-SN0001", first.Serial);
            Assert.AreEqual("JS-SN0002", second.Serial);
        }

        #endregion
    }
}
