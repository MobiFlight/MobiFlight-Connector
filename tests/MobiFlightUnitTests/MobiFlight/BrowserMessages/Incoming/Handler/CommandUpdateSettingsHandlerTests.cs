using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Incoming.Handler;
using MobiFlight.FSUIPC;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using System;
using MobiFlightProperties = MobiFlight.Properties;

namespace MobiFlightUnitTests.MobiFlight.BrowserMessages.Incoming.Handler
{
    [TestClass]
    public class CommandUpdateSettingsHandlerTests
    {
        private Mock<ExecutionManager> mockExecutionManager;
        private CommandUpdateSettingsHandler handler;
        private bool originalJoystickSupport;
        private bool originalMidiSupport;

        [TestInitialize]
        public void Setup()
        {
            originalJoystickSupport = MobiFlightProperties.Settings.Default.EnableJoystickSupport;
            originalMidiSupport = MobiFlightProperties.Settings.Default.EnableMidiSupport;

            mockExecutionManager = new Mock<ExecutionManager>(
                IntPtr.Zero,
                new Mock<XplaneCacheInterface>().Object,
                new Mock<SimConnectCacheInterface>().Object,
                new Mock<FSUIPCCacheInterface>().Object,
                new Mock<ProSimCacheInterface>().Object);

            handler = new CommandUpdateSettingsHandler(() => mockExecutionManager.Object);
        }

        [TestCleanup]
        public void Cleanup()
        {
            MobiFlightProperties.Settings.Default.EnableJoystickSupport = originalJoystickSupport;
            MobiFlightProperties.Settings.Default.EnableMidiSupport = originalMidiSupport;
            MobiFlightProperties.Settings.Default.Save();

            // Stale ExecutionManager subscribers on the singleton would otherwise leak into other test classes
            MessageExchange.Instance.ClearSubscriptions();
        }

        #region Controller support changes

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Handle_ShouldRestartOnlyJoystickManager_WhenJoystickSupportChanged(bool initialJoystickSupport)
        {
            // Arrange
            SetControllerSupport(initialJoystickSupport, true);
            var message = CreateMessage(!initialJoystickSupport, true);

            // Act
            handler.Handle(message);

            // Assert
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Once);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Never);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Handle_ShouldRestartOnlyMidiBoardManager_WhenMidiSupportChanged(bool initialMidiSupport)
        {
            // Arrange
            SetControllerSupport(true, initialMidiSupport);
            var message = CreateMessage(true, !initialMidiSupport);

            // Act
            handler.Handle(message);

            // Assert
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Once);
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Never);
        }

        [TestMethod]
        public void Handle_ShouldRestartBothManagers_WhenBothSupportSettingsChanged()
        {
            // Arrange
            SetControllerSupport(true, true);
            var message = CreateMessage(false, false);

            // Act
            handler.Handle(message);

            // Assert
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Once);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Once);
        }

        [TestMethod]
        public void Handle_ShouldNotRestartControllerManagers_WhenSupportSettingsUnchanged()
        {
            // Arrange
            SetControllerSupport(true, false);
            var message = CreateMessage(true, false);

            // Act
            handler.Handle(message);

            // Assert
            mockExecutionManager.Verify(m => m.RestartJoystickManager(), Times.Never);
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Never);
        }

        #endregion

        #region Error handling

        [TestMethod]
        public void Handle_ShouldKeepSavedSettings_WhenRestartingControllerManagerFails()
        {
            // Arrange
            SetControllerSupport(true, true);
            mockExecutionManager
                .Setup(m => m.RestartJoystickManager())
                .Throws(new InvalidOperationException("Restart failed"));
            var message = CreateMessage(false, true);

            // Act
            handler.Handle(message);

            // Assert
            Assert.IsFalse(MobiFlightProperties.Settings.Default.EnableJoystickSupport);
            Assert.IsTrue(MobiFlightProperties.Settings.Default.EnableMidiSupport);
        }

        [TestMethod]
        public void Handle_ShouldStillRestartMidiBoardManager_WhenJoystickManagerRestartFails()
        {
            // Arrange
            SetControllerSupport(true, true);
            mockExecutionManager
                .Setup(m => m.RestartJoystickManager())
                .Throws(new InvalidOperationException("Restart failed"));
            var message = CreateMessage(false, false);

            // Act
            handler.Handle(message);

            // Assert
            mockExecutionManager.Verify(m => m.RestartMidiBoardManager(), Times.Once);
        }

        [TestMethod]
        public void Handle_ShouldApplySupportSettings_WhenNoExecutionManagerIsAvailable()
        {
            // Arrange
            SetControllerSupport(true, true);
            var handlerWithoutExecutionManager = new CommandUpdateSettingsHandler();
            var message = CreateMessage(false, false);

            // Act
            handlerWithoutExecutionManager.Handle(message);

            // Assert
            Assert.IsFalse(MobiFlightProperties.Settings.Default.EnableJoystickSupport);
            Assert.IsFalse(MobiFlightProperties.Settings.Default.EnableMidiSupport);
        }

        #endregion

        private static void SetControllerSupport(bool joystickSupport, bool midiSupport)
        {
            MobiFlightProperties.Settings.Default.EnableJoystickSupport = joystickSupport;
            MobiFlightProperties.Settings.Default.EnableMidiSupport = midiSupport;
        }

        private static CommandUpdateSettings CreateMessage(bool joystickSupport, bool midiSupport)
        {
            // Start from the current settings so only the support flags differ
            var settings = new Settings(MobiFlightProperties.Settings.Default)
            {
                EnableJoystickSupport = joystickSupport,
                EnableMidiSupport = midiSupport
            };

            return new CommandUpdateSettings { Settings = settings };
        }
    }
}
