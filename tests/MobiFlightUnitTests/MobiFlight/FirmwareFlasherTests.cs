using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using System.Collections.Generic;

namespace MobiFlightUnitTests.MobiFlight
{
    [TestClass]
    public class FirmwareFlasherTests
    {
        private static AvrDudeSettings CreateAvrDudeSettings(int? attempts = null)
        {
            return new AvrDudeSettings
            {
                Device = "atmega2560",
                Programmer = "wiring",
                BaudRates = new List<string> { "115200" },
                Attempts = attempts
            };
        }

        #region Picking the flasher

        [TestMethod]
        public void GetFlasher_ShouldReturnAvrDudeFlasher_WhenTheBoardHasAvrDudeSettings()
        {
            // Arrange
            var board = new Board { AvrDudeSettings = CreateAvrDudeSettings() };

            // Act
            var flasher = MobiFlightFirmwareUpdater.GetFlasher(board);

            // Assert
            Assert.IsInstanceOfType<AvrDudeFlasher>(flasher);
        }

        [TestMethod]
        public void GetFlasher_ShouldReturnUsbDriveFlasher_WhenTheBoardHasUsbDriveSettings()
        {
            // Arrange
            var board = new Board { UsbDriveSettings = new UsbDriveSettings() };

            // Act
            var flasher = MobiFlightFirmwareUpdater.GetFlasher(board);

            // Assert
            Assert.IsInstanceOfType<UsbDriveFlasher>(flasher);
        }

        [TestMethod]
        public void GetFlasher_ShouldReturnNull_WhenTheBoardHasNoFlashSettings()
        {
            // Arrange
            var board = new Board();

            // Act
            var flasher = MobiFlightFirmwareUpdater.GetFlasher(board);

            // Assert
            Assert.IsNull(flasher);
        }

        #endregion

        #region avrdude

        [TestMethod]
        public void BuildArguments_ShouldMatchTheClassicCommandLine_WhenNoAttemptsAreSet()
        {
            // Arrange
            var settings = CreateAvrDudeSettings();

            // Act
            var arguments = AvrDudeFlasher.BuildArguments(@"C:\avr\etc\avrdude.conf", settings, "COM5", "115200", @"C:\firmware\mobiflight_mega_2_5_1.hex");

            // Assert
            Assert.AreEqual(@"-C""C:\avr\etc\avrdude.conf"" -patmega2560 -cwiring -PCOM5 -b115200 -D -Uflash:w:""C:\firmware\mobiflight_mega_2_5_1.hex"":i", arguments);
        }

        [TestMethod]
        public void BuildArguments_ShouldPassTheAttempts_WhenTheBoardDefinitionSetsThem()
        {
            // Arrange
            var settings = CreateAvrDudeSettings(attempts: 3);

            // Act
            var arguments = AvrDudeFlasher.BuildArguments(@"C:\avr\etc\avrdude.conf", settings, "COM5", "57600", @"C:\firmware\mobiflight_mega_2_5_1.hex");

            // Assert
            Assert.AreEqual(@"-C""C:\avr\etc\avrdude.conf"" -x attempts=3 -patmega2560 -cwiring -PCOM5 -b57600 -D -Uflash:w:""C:\firmware\mobiflight_mega_2_5_1.hex"":i", arguments);
        }

        [TestMethod]
        public void WaitForPort_ShouldReturnTrue_WhenThePortShowsUp()
        {
            // Arrange
            var scans = 0;
            string[] GetPortNames() => ++scans < 3 ? ["COM3"] : ["COM3", "COM7"];

            // Act
            var result = AvrDudeFlasher.WaitForPort(GetPortNames, "COM7", 5000);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(3, scans);
        }

        [TestMethod]
        public void WaitForPort_ShouldReturnFalse_WhenThePortDoesNotShowUpInTime()
        {
            // Act
            var result = AvrDudeFlasher.WaitForPort(() => ["COM3"], "COM7", 250);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void IsInstalled_ShouldBeFalse_WhenAvrDudeIsMissing()
        {
            // Arrange
            var flasher = new AvrDudeFlasher(@"C:\does-not-exist");

            // Act
            var isInstalled = flasher.IsInstalled;

            // Assert
            Assert.IsFalse(isInstalled);
        }

        #endregion
    }
}
