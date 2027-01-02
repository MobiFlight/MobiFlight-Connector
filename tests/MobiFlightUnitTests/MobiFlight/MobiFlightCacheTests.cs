using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using MobiFlightProperties = MobiFlight.Properties;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class MobiFlightCacheTests
    {
        [TestMethod()]
        public void StartKeepAwake_CallsDeactivateConnectedModulePowerSave_Immediately()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var mockModule = new Mock<MobiFlightModule>("COM1", CreateMinimalBoard());

            // Add a mock module to the cache
            cache.AddTestModule("SERIAL1", mockModule.Object);

            // Act
            cache.StartKeepAwake();

            // Assert
            mockModule.Verify(m => m.SetPowerSaveMode(false), Times.Once(),
                "SetPowerSaveMode(false) should be called immediately when StartKeepAwake is invoked");
        }

        [TestMethod()]
        public void StopKeepAwake_CallsActivateConnectedModulePowerSave()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var mockModule = new Mock<MobiFlightModule>("COM1", CreateMinimalBoard());

            // Add a mock module to the cache
            cache.AddTestModule("SERIAL1", mockModule.Object);

            // Act
            cache.StopKeepAwake();

            // Assert
            mockModule.Verify(m => m.SetPowerSaveMode(true), Times.Once(),
                "SetPowerSaveMode(true) should be called when StopKeepAwake is invoked");
        }

        [TestMethod]
        public void GetModules_ReturnsTheConnectedModules_WhenAnotherModuleIsDisconnected()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var connectedModule = new Mock<MobiFlightModule>("COM1", CreateMinimalBoard());
            var disconnectedModule = new Mock<MobiFlightModule>("COM2", CreateMinimalBoard());
            typeof(MobiFlightModule).GetField("connected", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(connectedModule.Object, true);
            cache.AddTestModule("SERIAL1", connectedModule.Object);
            cache.AddTestModule("SERIAL2", disconnectedModule.Object);

            // Act
            var modules = cache.GetModules().ToList();

            // Assert
            CollectionAssert.AreEqual(new[] { connectedModule.Object }, modules);
        }

        [TestMethod]
        public void Shutdown_RaisesClosed_WhenAModuleIsDisconnected()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var disconnectedModule = new Mock<MobiFlightModule>("COM2", CreateMinimalBoard());
            cache.AddTestModule("SERIAL2", disconnectedModule.Object);
            var closed = false;
            cache.Closed += (sender, e) => closed = true;

            // Act
            var result = cache.Shutdown();

            // Assert
            Assert.IsTrue(closed);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void UpdateConnectedModuleName_UpdatesModuleNameInCache()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            cache.GetAvailableComModules().Add(new MobiFlightModuleInfo { Serial = "SERIAL1", Name = "OldName" });

            // Use a REAL module instance - no mocking needed!
            var cachedModule = new MobiFlightModule("COM1", CreateMinimalBoard());
            cachedModule.Serial = "SERIAL1";
            cachedModule.Version = "1.0.0"; // So HasMfFirmware() returns true
            cachedModule.Name = "OldName";
            cache.AddTestModule("SERIAL1", cachedModule);

            // Create another REAL module with the new name
            var updatedModule = new MobiFlightModule("COM2", CreateMinimalBoard());
            updatedModule.Serial = "SERIAL1";
            updatedModule.Version = "1.0.0"; // So HasMfFirmware() returns true
            updatedModule.Name = "NewName";

            // Act - call with the updated module
            cache.UpdateConnectedModuleName(updatedModule);

            // Assert - verify BOTH instances were updated by the method
            var availableComModule = cache.GetAvailableComModules().First();
            Assert.IsNotNull(availableComModule);
            Assert.AreEqual("NewName", availableComModule.Name, "MobiFlightModuleInfo.Name should be updated to 'NewName' in AvailableComModules");
            Assert.AreEqual("SERIAL1", availableComModule.Serial, "Serial should remain unchanged in AvailableComModules");

            // The cached module should now have the new name
            Assert.AreEqual("NewName", cachedModule.Name, "The cached module's Name property should be updated by UpdateConnectedModuleName");
        }

        #region Ignored ports

        [TestMethod]
        [DataRow(null, "COM7", true, "COM7")]
        [DataRow("COM3,COM9", "COM7", true, "COM3,COM7,COM9")]
        [DataRow("COM3,COM7", "COM7", true, "COM3,COM7")]
        [DataRow("COM3,COM7", "COM7", false, "COM3")]
        [DataRow(" COM3, COM7 ,", "COM7", false, "COM3")]
        [DataRow("COM3", "COM7", false, "COM3")]
        [DataRow("COM7", "COM7", false, "")]
        public void UpdateIgnoredPortsList_ShouldAddOrRemoveThePortOnce_WhenIgnoredChanges(string ignoredPorts, string port, bool ignored, string expected)
        {
            // Act
            var result = MobiFlightCache.UpdateIgnoredPortsList(ignoredPorts, port, ignored);

            // Assert
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void SetPortIgnored_ShouldActivateTheIgnoreListOnlyWhileItHasPorts_WhenPortIsNotConnected()
        {
            // Arrange
            var settings = MobiFlightProperties.Settings.Default;
            var originalIgnoreComPorts = settings.IgnoreComPorts;
            var originalIgnoredComPortsList = settings.IgnoredComPortsList;
            settings.IgnoreComPorts = false;
            settings.IgnoredComPortsList = "";
            var cache = new MobiFlightCache();

            try
            {
                // Act
                cache.SetPortIgnored("COM7", true);

                // Assert
                Assert.AreEqual("COM7", settings.IgnoredComPortsList);
                Assert.IsTrue(settings.IgnoreComPorts);

                // Act
                cache.SetPortIgnored("COM7", false);

                // Assert
                Assert.AreEqual("", settings.IgnoredComPortsList);
                Assert.IsFalse(settings.IgnoreComPorts);
            }
            finally
            {
                settings.IgnoreComPorts = originalIgnoreComPorts;
                settings.IgnoredComPortsList = originalIgnoredComPortsList;
            }
        }

        [TestMethod]
        public void SetPortIgnored_ShouldRaiseIgnoredPortDetected_WhenConnectedPortGetsIgnored()
        {
            // Arrange
            var settings = MobiFlightProperties.Settings.Default;
            var originalIgnoreComPorts = settings.IgnoreComPorts;
            var originalIgnoredComPortsList = settings.IgnoredComPortsList;
            settings.IgnoredComPortsList = "";
            var cache = new TestableMobiFlightCache();
            cache.GetAvailableComModules().Add(new MobiFlightModuleInfo { Port = "COM7", Type = "TestBoard", Board = CreateMinimalBoard() });
            var raised = 0;
            cache.IgnoredPortDetected += (s, e) => raised++;

            try
            {
                // Act
                cache.SetPortIgnored("COM7", true);

                // Assert
                Assert.AreEqual(1, raised);
                var ignoredPort = cache.GetAvailableComModules().Single(m => m.Port == "COM7");
                Assert.AreEqual(MobiFlightModule.TYPE_IGNORED, ignoredPort.Type);
            }
            finally
            {
                settings.IgnoreComPorts = originalIgnoreComPorts;
                settings.IgnoredComPortsList = originalIgnoredComPortsList;
            }
        }

        #endregion

        // Testable subclass to expose internal members for testing
        private class TestableMobiFlightCache : MobiFlightCache
        {
            public void AddTestModule(string serial, MobiFlightModule module)
            {
                // Use reflection to access the private Modules dictionary
                var modulesField = typeof(MobiFlightCache).GetField("Modules",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var modules = modulesField.GetValue(this) as System.Collections.Concurrent.ConcurrentDictionary<string, MobiFlightModule>;
                modules.TryAdd(serial, module);
            }

            public List<MobiFlightModuleInfo> GetAvailableComModules()
            {
                var availableComModulesField = typeof(MobiFlightCache).GetField("AvailableComModules",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return availableComModulesField.GetValue(this) as List<MobiFlightModuleInfo>;
            }
        }
        private static Board CreateMinimalBoard()
        {
            return new Board
            {
                Info = new Info
                {
                    MobiFlightType = "TestType",
                    FriendlyName = "TestBoard",
                    FirmwareBaseName = "test",
                    FirmwareExtension = "hex"
                },
                Connection = new Connection
                {
                    ConnectionDelay = 0,
                    TimeoutForFirmwareUpdate = 15000
                },
                AvrDudeSettings = new AvrDudeSettings
                {
                    Timeout = 15000
                },
                HardwareIds = new List<string>(),
                ModuleLimits = new ModuleLimits(),
                Pins = new List<MobiFlightPin>(),
                UsbDriveSettings = new UsbDriveSettings()
            };
        }
    }
}