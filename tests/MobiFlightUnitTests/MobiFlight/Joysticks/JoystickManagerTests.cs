using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.Controllers;
using MobiFlight.Joysticks;
using System.Collections.Generic;

namespace MobiFlightUnitTests.MobiFlight.Joysticks
{
    [TestClass()]
    public class JoystickManagerTests
    {
        /// <summary>Stands in for a joystick without requiring a DirectInput device.</summary>
        class NamedJoystick : Joystick
        {
            private readonly string name;
            private readonly string serial;

            public NamedJoystick(string name, string serial = null) : base(null, new JoystickDefinition { InstanceName = name })
            {
                this.name = name;
                this.serial = serial ?? $"{SerialPrefix}{name}";
            }

            public override string Name => name;

            public override string Serial => serial;
        }

        private static JoystickManager CreateManager()
        {
            var json = "{}";
            return new JoystickManager(new ControllerSettingsStore(() => json, updated => json = updated));
        }

        #region TryExcludeJoystick

        [TestMethod()]
        public void TryExcludeJoystick_WhenJoystickIsExcluded_AddsItToExcludedJoysticks()
        {
            // Arrange
            var manager = CreateManager();
            var joystick = new NamedJoystick("EFIS Cube");
            var legacyExcludedJoysticks = new List<string> { "EFIS Cube" };

            // Act
            var result = manager.TryExcludeJoystick(joystick, legacyExcludedJoysticks);

            // Assert
            Assert.IsTrue(result);
            Assert.Contains(joystick, manager.GetExcludedJoysticks());
        }

        [TestMethod()]
        public void TryExcludeJoystick_WhenJoystickIsNotExcluded_DoesNotAddIt()
        {
            // Arrange
            var manager = CreateManager();
            var joystick = new NamedJoystick("FCU Cube");
            var legacyExcludedJoysticks = new List<string> { "EFIS Cube" };

            // Act
            var result = manager.TryExcludeJoystick(joystick, legacyExcludedJoysticks);

            // Assert
            Assert.IsFalse(result);
            Assert.DoesNotContain(joystick, manager.GetExcludedJoysticks());
        }

        [TestMethod()]
        public void TryExcludeJoystick_WhenIdenticalJoystickIsDisabledBySerial_ExcludesOnlyThatJoystick()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            var manager = new JoystickManager(store);
            var first = new NamedJoystick("BU0836 Interface", "JS-1");
            var second = new NamedJoystick("BU0836 Interface", "JS-2");
            store.RegisterDetectedController("JS-2", "BU0836 Interface", ControllerType.Joystick, []);
            store.SetEnabled("JS-2", false);

            // Act
            var firstExcluded = manager.TryExcludeJoystick(first, []);
            var secondExcluded = manager.TryExcludeJoystick(second, []);

            // Assert
            Assert.IsFalse(firstExcluded);
            Assert.IsTrue(secondExcluded);
            Assert.HasCount(1, manager.GetExcludedJoysticks());
        }

        #endregion
    }
}
