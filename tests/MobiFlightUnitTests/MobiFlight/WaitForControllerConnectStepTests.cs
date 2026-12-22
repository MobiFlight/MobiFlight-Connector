using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace MobiFlight.Tests
{
    [TestClass]
    public class WaitForControllerConnectStepTests
    {
        private EventHandler moduleConnected;

        private void Subscribe(EventHandler handler) => moduleConnected += handler;

        private void Unsubscribe(EventHandler handler) => moduleConnected -= handler;

        private static MobiFlightModule CreateFlashedBoard(string mobiFlightType, string serial, string port = "COM7")
        {
            var board = new Board { Info = new Info { MobiFlightType = mobiFlightType, FriendlyName = "Raspberry Pico" } };
            // the board has MobiFlight firmware
            return new MobiFlightModule(port, board) { Version = "3.1.4", Serial = serial };
        }

        private static MobiFlightModule CreateBoardInBootloaderMode()
        {
            var board = new Board { Info = new Info { MobiFlightType = "MobiFlight RaspiPico", FriendlyName = "Raspberry Pico" } };
            return new MobiFlightModule("E:\\", board);
        }

        [TestMethod]
        public async Task WatchForBoard_ShouldCompleteWithTheFirstFlashedBoardOfTheType()
        {
            // Arrange
            var connectedBoard = WaitForControllerConnectStep.WatchForBoard("MobiFlight RaspiPico", Subscribe, Unsubscribe);
            var otherType = CreateFlashedBoard("MobiFlight Mega", "SN-MEGA");
            var withoutFirmware = new MobiFlightModule("E:\\", otherType.Board);
            var pico = CreateFlashedBoard("MobiFlight RaspiPico", "SN-PICO");

            // Act
            moduleConnected?.Invoke(otherType, EventArgs.Empty);
            moduleConnected?.Invoke(withoutFirmware, EventArgs.Empty);
            moduleConnected?.Invoke(pico, EventArgs.Empty);

            // Assert
            Assert.AreSame(pico, await connectedBoard);
            Assert.IsNull(moduleConnected);
        }

        [TestMethod]
        public async Task WaitAsync_ShouldGiveTheModuleTheSerialOfTheBoardThatCameBack()
        {
            // Arrange
            var module = CreateBoardInBootloaderMode();
            var connectedBoard = WaitForControllerConnectStep.WatchForBoard("MobiFlight RaspiPico", Subscribe, Unsubscribe);
            moduleConnected?.Invoke(CreateFlashedBoard("MobiFlight RaspiPico", "SN-PICO"), EventArgs.Empty);

            // Act
            var result = await WaitForControllerConnectStep.WaitAsync(module, connectedBoard, 1000);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual("SN-PICO", module.Serial);
        }

        [TestMethod]
        public async Task WaitAsync_ShouldFailAndWaitAgainOnTheNextTry_WhenTheBoardDoesNotComeBackInTime()
        {
            // Arrange
            var module = CreateBoardInBootloaderMode();
            var connectedBoard = WaitForControllerConnectStep.WatchForBoard("MobiFlight RaspiPico", Subscribe, Unsubscribe);

            // Act
            var firstTry = await WaitForControllerConnectStep.WaitAsync(module, connectedBoard, 10);
            moduleConnected?.Invoke(CreateFlashedBoard("MobiFlight RaspiPico", "SN-PICO"), EventArgs.Empty);
            var secondTry = await WaitForControllerConnectStep.WaitAsync(module, connectedBoard, 1000);

            // Assert
            Assert.IsFalse(firstTry);
            Assert.IsTrue(secondTry);
            Assert.AreEqual("SN-PICO", module.Serial);
        }
    }
}
