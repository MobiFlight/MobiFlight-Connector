using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MobiFlight.Monitors.Tests
{
    [TestClass]
    public class SerialPortMonitorTests
    {
        #region GetVendorAndProductId

        [TestMethod]
        [DataRow("VID_1B4F&PID_9206&REV_0100&MI_00", "1B4F", "9206")]
        [DataRow("VID_2341&PID_0042", "2341", "0042")]
        [DataRow("vid_1a86&pid_7523", "1A86", "7523")]
        [DataRow("VID_0403+PID_6001+A50285BI", "0403", "6001")]
        public void GetVendorAndProductId_ShouldReturnBothIdsInUpperCase_WhenHardwareIdHasThem(string hardwareId, string expectedVendorId, string expectedProductId)
        {
            // Act
            var (vendorId, productId) = SerialPortMonitor.GetVendorAndProductId(hardwareId);

            // Assert
            Assert.AreEqual(expectedVendorId, vendorId);
            Assert.AreEqual(expectedProductId, productId);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("E:\\")]
        public void GetVendorAndProductId_ShouldReturnNulls_WhenHardwareIdHasNoIds(string hardwareId)
        {
            // Act
            var (vendorId, productId) = SerialPortMonitor.GetVendorAndProductId(hardwareId);

            // Assert
            Assert.IsNull(vendorId);
            Assert.IsNull(productId);
        }

        #endregion
    }
}
