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
    public class CommandUpdateControllerSettingsHandlerTests
    {
        private Mock<ExecutionManager> mockExecutionManager;
        private ControllerSettingsStore store;
        private CommandUpdateControllerSettingsHandler handler;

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
            store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, []);
            store.RegisterDetectedController("MI-1", "X-TOUCH MINI", ControllerType.Midi, []);
            mockExecutionManager.Object.ControllerSettings = store;

            handler = new CommandUpdateControllerSettingsHandler(() => mockExecutionManager.Object);
        }

        [TestCleanup]
        public void Cleanup()
        {
            // Stale ExecutionManager subscribers on the singleton would otherwise leak into other test classes
            MessageExchange.Instance.ClearSubscriptions();
        }

        #region Enable and disable

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Handle_ShouldStoreStateAndRestartJoystickManager_WhenHidControllerChanges(bool enabled)
        {
            // Arrange
            store.SetEnabled("JS-1", !enabled);

            // Act
            handler.Handle(new CommandUpdateControllerSettings { Serial = "JS-1", Enabled = enabled });

            // Assert
            Assert.AreEqual(enabled, store.GetAll()["JS-1"].Enabled);
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Once);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Never);
        }

        [TestMethod]
        public void Handle_ShouldStoreStateAndRestartMidiBoardManager_WhenMidiControllerChanges()
        {
            // Arrange
            var message = new CommandUpdateControllerSettings { Serial = "MI-1", Enabled = false };

            // Act
            handler.Handle(message);

            // Assert
            Assert.IsFalse(store.GetAll()["MI-1"].Enabled);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Once);
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Never);
        }

        #endregion

        #region Invalid input

        [TestMethod]
        public void Handle_ShouldNotRestartAnyManager_WhenControllerIsUnknown()
        {
            // Arrange
            var message = new CommandUpdateControllerSettings { Serial = "JS-unknown", Enabled = false };

            // Act
            handler.Handle(message);

            // Assert
            Assert.DoesNotContain("JS-unknown", store.GetAll().Keys);
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Never);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Never);
        }

        [TestMethod]
        public void Handle_ShouldNotThrow_WhenMessageIsNull()
        {
            // Act
            handler.Handle(null);

            // Assert
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Never);
        }

        [TestMethod]
        public void Handle_ShouldKeepStoredState_WhenRestartFails()
        {
            // Arrange
            mockExecutionManager
                .Setup(m => m.RestartJoystickManager())
                .Throws(new InvalidOperationException("Restart failed"));
            var message = new CommandUpdateControllerSettings { Serial = "JS-1", Enabled = false };

            // Act
            handler.Handle(message);

            // Assert
            Assert.IsFalse(store.GetAll()["JS-1"].Enabled);
        }

        #endregion
    }
}
