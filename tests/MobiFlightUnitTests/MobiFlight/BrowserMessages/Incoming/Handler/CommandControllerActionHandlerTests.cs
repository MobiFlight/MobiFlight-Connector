using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Incoming.Handler;
using MobiFlight.Firmware;
using MobiFlight.FSUIPC;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MobiFlightUnitTests.MobiFlight.BrowserMessages.Incoming.Handler
{
    [TestClass]
    public class CommandControllerActionHandlerTests
    {
        private Mock<ExecutionManager> mockExecutionManager;
        private CommandControllerActionHandler handler;
        private readonly Func<string, string> askForSavePath = name => $"{name}.mfmc";

        [TestInitialize]
        public void Setup()
        {
            mockExecutionManager = new Mock<ExecutionManager>(
                IntPtr.Zero,
                new Mock<XplaneCacheInterface>().Object,
                new Mock<SimConnectCacheInterface>().Object,
                new Mock<FSUIPCCacheInterface>().Object,
                new Mock<ProSimCacheInterface>().Object);
            mockExecutionManager.Setup(m => m.UpdateFirmwareAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            mockExecutionManager.Setup(m => m.InstallFirmwareAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(Task.CompletedTask);
            mockExecutionManager.Setup(m => m.RemoveFirmwareAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            mockExecutionManager.Setup(m => m.RetryFirmwareJobAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            mockExecutionManager.Setup(m => m.UploadDeviceConfigurationAsync(It.IsAny<string>(), It.IsAny<List<BaseDevice>>())).Returns(Task.CompletedTask);

            handler = new CommandControllerActionHandler(() => mockExecutionManager.Object, askForSavePath);
        }

        [TestCleanup]
        public void Cleanup()
        {
            // Stale ExecutionManager subscribers on the singleton would otherwise leak into other test classes
            MessageExchange.Instance.ClearSubscriptions();
        }

        #region Update firmware

        [TestMethod]
        public async Task HandleAsync_ShouldUpdateTheFirmware_WhenTheActionIsUpdateFirmware()
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.updateFirmware, Serial = "SN-1" });

            // Assert
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync("SN-1"), Times.Once);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public async Task HandleAsync_ShouldDoNothing_WhenTheSerialIsMissing(string serial)
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.updateFirmware, Serial = serial });

            // Assert
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task HandleAsync_ShouldNotThrow_WhenTheUpdateThrows()
        {
            // Arrange
            mockExecutionManager.Setup(m => m.UpdateFirmwareAsync("SN-1")).ThrowsAsync(new InvalidOperationException("port gone"));

            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.updateFirmware, Serial = "SN-1" });

            // Assert
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync("SN-1"), Times.Once);
        }

        #endregion

        #region Install firmware

        [TestMethod]
        public async Task HandleAsync_ShouldInstallTheChosenFirmware_WhenTheActionIsInstallFirmware()
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.installFirmware, Serial = "PORT-COM5", MobiFlightType = "MobiFlight Mega" });

            // Assert
            mockExecutionManager.Verify(m => m.InstallFirmwareAsync("PORT-COM5", "MobiFlight Mega", null), Times.Once);
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task HandleAsync_ShouldInstallTheChosenDeviceConfiguration_WhenTheActionIsInstallFirmware()
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction
            {
                Action = CommandControllerActionType.installFirmware,
                Serial = "PORT-COM5",
                MobiFlightType = "MobiFlight Mega",
                DeviceConfig = "prototyping-board.mega.mfmc"
            });

            // Assert
            mockExecutionManager.Verify(m => m.InstallFirmwareAsync("PORT-COM5", "MobiFlight Mega", "prototyping-board.mega.mfmc"), Times.Once);
        }

        #endregion

        #region Remove firmware

        [TestMethod]
        public async Task HandleAsync_ShouldRemoveTheFirmware_WhenTheActionIsRemoveFirmware()
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.removeFirmware, Serial = "SN-1" });

            // Assert
            mockExecutionManager.Verify(m => m.RemoveFirmwareAsync("SN-1"), Times.Once);
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync(It.IsAny<string>()), Times.Never);
        }

        #endregion

        #region Try again

        [TestMethod]
        public async Task HandleAsync_ShouldTryTheFailedJobAgain_WhenTheActionIsRetryFirmwareJob()
        {
            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.retryFirmwareJob, Serial = "SN-1" });

            // Assert
            mockExecutionManager.Verify(m => m.RetryFirmwareJobAsync("SN-1"), Times.Once);
            mockExecutionManager.Verify(m => m.UpdateFirmwareAsync(It.IsAny<string>()), Times.Never);
        }

        #endregion

        #region Upload device configuration

        [TestMethod]
        public async Task HandleAsync_ShouldUploadTheDevices_WhenTheActionIsUploadDeviceConfiguration()
        {
            // Arrange
            var devices = new List<BaseDevice> { new Button { Name = "Battery master", Pin = "22" } };

            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.uploadDeviceConfiguration, Serial = "SN-1", Devices = devices });

            // Assert
            mockExecutionManager.Verify(m => m.UploadDeviceConfigurationAsync("SN-1", devices), Times.Once);
        }

        #endregion

        #region Save device configuration

        [TestMethod]
        public async Task HandleAsync_ShouldSaveTheDevices_WhenTheActionIsSaveDeviceConfiguration()
        {
            // Arrange
            var devices = new List<BaseDevice> { new Button { Name = "Battery master", Pin = "22" } };

            // Act
            await handler.HandleAsync(new CommandControllerAction { Action = CommandControllerActionType.saveDeviceConfiguration, Serial = "SN-1", Devices = devices });

            // Assert
            mockExecutionManager.Verify(m => m.SaveDeviceConfiguration("SN-1", devices, askForSavePath), Times.Once);
        }

        #endregion
    }
}
