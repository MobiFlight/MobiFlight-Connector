using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Nvan;
using System.Threading.Tasks;

namespace MobiFlight.Tests.Nvan
{
    [TestClass]
    public class NvanCacheTests
    {
        #region Not connected

        [TestMethod]
        public void IsConnected_ShouldReturnFalse_WhenNeverConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            var isConnected = cache.IsConnected();

            // Assert
            Assert.IsFalse(isConnected);
        }

        [TestMethod]
        public void ReadDataref_ShouldReturnZero_WhenNotConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            var value = cache.readDataref("glare.fcu.altWindow");

            // Assert
            Assert.AreEqual(0.0, value);
        }

        [TestMethod]
        public void TryReadDataref_ShouldReturnFalse_WhenNotConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            var known = cache.TryReadDataref("glare.fcu.hdgKnob", out var value);

            // Assert
            Assert.IsFalse(known);
            Assert.IsNull(value);
        }

        [TestMethod]
        public void WriteDataref_ShouldNotThrow_WhenNotConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            cache.writeDataref("glare.fcu.ap1.pressed", 1.0);

            // Assert
            Assert.IsFalse(cache.IsConnected());
        }

        [TestMethod]
        public async Task RefreshDataDefinitionsAsync_ShouldReturnFalse_WhenNotConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            var refreshed = await cache.RefreshDataDefinitionsAsync();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsEmpty(cache.GetDataRefDescriptions());
        }

        [TestMethod]
        public void Disconnect_ShouldNotRaiseClosed_WhenNeverConnected()
        {
            // Arrange
            var cache = new NvanCache();
            var closedRaised = false;
            cache.Closed += (s, e) => closedRaised = true;

            // Act
            var result = cache.Disconnect();

            // Assert
            Assert.IsTrue(result);
            Assert.IsFalse(closedRaised);
        }

        #endregion

        #region Connect

        [TestMethod]
        public void Connect_ShouldStayDisconnected_WhenNoSystemsIsListening()
        {
            // Arrange
            var oldHost = Properties.Settings.Default.NvanHost;
            var oldPort = Properties.Settings.Default.NvanPort;
            Properties.Settings.Default.NvanHost = "127.0.0.1";
            // nothing listens on port 1 on a test machine
            Properties.Settings.Default.NvanPort = 1;
            var cache = new NvanCache();

            try
            {
                // Act
                var started = cache.Connect();

                // Assert
                Assert.IsTrue(started);
                Assert.IsFalse(cache.IsConnected());
            }
            finally
            {
                cache.Disconnect();
                Properties.Settings.Default.NvanHost = oldHost;
                Properties.Settings.Default.NvanPort = oldPort;
            }
        }

        #endregion
    }
}
