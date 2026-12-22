using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;

namespace MobiFlightUnitTests.MobiFlight
{
    [TestClass]
    public class BoardDefinitionsTests
    {
        [TestMethod]
        [DataRow("MobiFlight Mega", @"Boards\mobiflight_mega.png")]
        [DataRow("CoreFlightTech FCU", @"Community\CoreFlightTech\boards\coreflighttech_fcu_mega.png")]
        // the project's logo, because the board has no picture of its own
        [DataRow("Kav Mega", @"Community\kavSimulations\logo.png")]
        public void LoadDefinitions_ShouldKeepThePathOfTheBoardPicture(string mobiFlightType, string boardPicturePath)
        {
            // Act
            BoardDefinitions.LoadDefinitions();

            // Assert
            var board = BoardDefinitions.GetBoardByMobiFlightType(mobiFlightType);
            Assert.AreEqual(boardPicturePath, board.Info.BoardPicturePath);
        }

        [TestMethod]
        public void GetBoardsByHardwareIdOrUsbVolumeLabel_ShouldFindTheBoardsOfAUsbDrive_WhenTheBoardIsInBootloaderMode()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();

            // Act
            var boards = BoardDefinitions.GetBoardsByHardwareIdOrUsbVolumeLabel("RPI-RP2");

            // Assert
            CollectionAssert.Contains(boards.ConvertAll(b => b.Info.MobiFlightType), "MobiFlight RaspiPico");
            Assert.IsTrue(boards.TrueForAll(b => b.UsbDriveSettings?.VolumeLabel == "RPI-RP2"));
        }

        [TestMethod]
        public void GetBoardsByHardwareIdOrUsbVolumeLabel_ShouldFindTheBoardsByTheirUsbId_WhenTheBoardIsAtASerialPort()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();

            // Act
            var boards = BoardDefinitions.GetBoardsByHardwareIdOrUsbVolumeLabel("VID_2341&PID_0042");

            // Assert
            CollectionAssert.Contains(boards.ConvertAll(b => b.Info.MobiFlightType), "MobiFlight Mega");
        }
    }
}
