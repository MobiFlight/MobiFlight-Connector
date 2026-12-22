using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Incoming.Handler;
using MobiFlight.Controllers;
using MobiFlight.FSUIPC;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using System;

namespace MobiFlightUnitTests.MobiFlight.BrowserMessages.Incoming.Handler
{
    [TestClass]
    public class CommandRemoveControllerHandlerTests
    {
        private Mock<ExecutionManager> mockExecutionManager;
        private ControllerSettingsStore store;
        private CommandRemoveControllerHandler handler;

        [TestInitialize]
        public void Setup()
        {
            mockExecutionManager = new Mock<ExecutionManager>(
                IntPtr.Zero,
                new Mock<XplaneCacheInterface>().Object,
                new Mock<SimConnectCacheInterface>().Object,
                new Mock<FSUIPCCacheInterface>().Object,
                new Mock<ProSimCacheInterface>().Object);

            var json = "{}";
            store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("JS-1", "MOZA MA3F Control Module", ControllerType.Joystick, []);
            store.RegisterDetectedController("JS-2", "MOZA MA3F Control Module", ControllerType.Joystick, []);
            mockExecutionManager.Object.ControllerSettings = store;

            handler = new CommandRemoveControllerHandler(() => mockExecutionManager.Object);
        }

        [TestCleanup]
        public void Cleanup()
        {
            // Stale ExecutionManager subscribers on the singleton would otherwise leak into other test classes
            MessageExchange.Instance.ClearSubscriptions();
        }

        [TestMethod]
        public void Handle_ShouldForgetControllerAndPublishList_WhenControllerIsKnown()
        {
            // Act
            handler.Handle(new CommandRemoveController { Serial = "JS-1" });

            // Assert
            Assert.IsFalse(store.GetAll().ContainsKey("JS-1"));
            Assert.IsTrue(store.GetAll().ContainsKey("JS-2"));
            mockExecutionManager.Verify(m => m.PublishConnectedDevices(), Times.Once);
        }

        [TestMethod]
        public void Handle_ShouldStopIgnoringPort_WhenControllerIsAPort()
        {
            // Act
            handler.Handle(new CommandRemoveController { Serial = "PORT-COM5" });

            // Assert
            mockExecutionManager.Verify(m => m.SetSerialPortControllerEnabled("PORT-COM5", true), Times.Once);
        }

        [TestMethod]
        public void Handle_ShouldStopIgnoringItsPortAndForgetIt_WhenControllerIsAMobiFlightBoard()
        {
            // Arrange
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, [], "COM7");

            // Act
            handler.Handle(new CommandRemoveController { Serial = "SN-1" });

            // Assert
            mockExecutionManager.Verify(m => m.SetSerialPortControllerEnabled("SN-1", true), Times.Once);
            Assert.IsFalse(store.GetAll().ContainsKey("SN-1"));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void Handle_ShouldKeepAllControllers_WhenSerialIsMissing(string serial)
        {
            // Act
            handler.Handle(new CommandRemoveController { Serial = serial });

            // Assert
            Assert.AreEqual(2, store.GetAll().Count);
            mockExecutionManager.Verify(m => m.PublishConnectedDevices(), Times.Never);
        }

        [TestMethod]
        public void Handle_ShouldNotThrow_WhenMessageIsNull()
        {
            // Act
            handler.Handle(null);

            // Assert
            Assert.AreEqual(2, store.GetAll().Count);
        }
    }
}
