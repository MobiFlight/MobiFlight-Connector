using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace MobiFlight.Tests
{
    [TestClass]
    public class ClearFirmwareInfoStepTests
    {
        [TestMethod]
        public void ClearFirmwareInfo_ShouldTurnTheBoardIntoACompatibleBoard()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();
            var cache = new MobiFlightCache();
            var board = new Board { Info = new Info { MobiFlightType = "MobiFlight Mega", FriendlyName = "Arduino Mega 2560" } };
            // the board had MobiFlight firmware before its firmware was removed
            var module = new MobiFlightModule("COM5", board) { Version = "3.1.4", Serial = "SN-123", HardwareId = "VID_2341&PID_0042" };
            cache.RefreshModule(module);

            // Act
            ClearFirmwareInfoStep.ClearFirmwareInfo(module, cache);

            // Assert
            var detected = cache.GetDetectedCompatibleModules().Single();
            Assert.AreEqual("COM5", detected.Port);
            Assert.IsFalse(detected.HasMfFirmware());
            Assert.IsNull(cache.GetModuleBySerial("SN-123"));
        }
    }
}
