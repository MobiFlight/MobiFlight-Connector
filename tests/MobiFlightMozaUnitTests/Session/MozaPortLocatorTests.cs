namespace MobiFlightMoza.Session.Tests
{
    [TestClass]
    public class MozaPortLocatorTests
    {
        #region TryParsePnpEntity

        [TestMethod]
        public void TryParsePnpEntity_TypicalUsbCaption_ParsesVendorProductAndPort()
        {
            // Arrange
            string hardwareId = "USB\\VID_1B4F&PID_9206&REV_0100&MI_00";
            string caption = "USB Serial Device (COM22)";
            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, null, null, out var info);
            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual(0x1B4F, info.VendorId);
            Assert.AreEqual(0x9206, info.ProductId);
            Assert.AreEqual("COM22", info.PortName);
        }

        [TestMethod]
        public void TryParsePnpEntity_NoVidPidInHardwareId_ReturnsFalse()
        {
            // Arrange
            string hardwareId = "ROOT\\SOMETHING\\0000";
            string caption = "Some Device (COM4)";
            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, null, null, out _);
            // Assert
            Assert.IsFalse(parsed);
        }

        [TestMethod]
        public void TryParsePnpEntity_CaptionWithoutComPort_ReturnsFalse()
        {
            // Arrange - Issue 1778 shape: a device renamed in Device Manager, dropping the port.
            string hardwareId = "USB\\VID_1B4F&PID_9206&MI_00";
            string caption = "My Renamed Device";
            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, null, null, out _);
            // Assert
            Assert.IsFalse(parsed);
        }

        [TestMethod]
        public void TryParsePnpEntity_EmptyHardwareIdOrCaption_ReturnsFalse()
        {
            Assert.IsFalse(MozaPortLocator.TryParsePnpEntity("", "USB Serial Device (COM4)", null, null, out _));
            Assert.IsFalse(MozaPortLocator.TryParsePnpEntity("USB\\VID_1B4F&PID_9206", "", null, null, out _));
        }

        [TestMethod]
        public void TryParsePnpEntity_ShouldTakeSerialFromParent_WhenPortIsCompositeInterfaceNode()
        {
            // Arrange - composite HID + CDC device: the COM port is interface MI_00, its parent is the USB device node.
            string hardwareId = "USB\\VID_346E&PID_1304&REV_0100&MI_00";
            string caption = "USB Serial Device (COM5)";
            string pnpDeviceId = "USB\\VID_346E&PID_1304&MI_00\\6&1A2B3C4D&0&0000";
            string parentInstanceId = "USB\\VID_346E&PID_1304\\SN0001";

            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, pnpDeviceId, parentInstanceId, out var info);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual("COM5", info.PortName);
            Assert.AreEqual("SN0001", info.SerialNumber);
        }

        [TestMethod]
        public void TryParsePnpEntity_ShouldTakeSerialFromOwnId_WhenPortIsUsbDeviceNode()
        {
            // Arrange - single-function CDC device: the COM port is the USB device node, its parent is the root hub.
            string hardwareId = "USB\\VID_346E&PID_1304&REV_0100";
            string caption = "USB Serial Device (COM6)";
            string pnpDeviceId = "USB\\VID_346E&PID_1304\\SN0002";
            string parentInstanceId = "USB\\ROOT_HUB30\\4&2B1C3D4E&0&0";

            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, pnpDeviceId, parentInstanceId, out var info);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual("COM6", info.PortName);
            Assert.AreEqual("SN0002", info.SerialNumber);
        }

        [TestMethod]
        [DataRow("USB\\VID_346E&PID_1304\\5&2F3A4B5C&0&3")]
        [DataRow(null)]
        public void TryParsePnpEntity_ShouldParsePortWithoutSerial_WhenParentHasNoSerial(string parentInstanceId)
        {
            // Arrange - device without a serial descriptor (Windows-generated ID), or parent lookup failed.
            string hardwareId = "USB\\VID_346E&PID_1304&REV_0100&MI_00";
            string caption = "USB Serial Device (COM7)";
            string pnpDeviceId = "USB\\VID_346E&PID_1304&MI_00\\6&1A2B3C4D&0&0000";

            // Act
            bool parsed = MozaPortLocator.TryParsePnpEntity(hardwareId, caption, pnpDeviceId, parentInstanceId, out var info);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual("COM7", info.PortName);
            Assert.IsNull(info.SerialNumber);
        }

        #endregion

        #region IsMatchingPort

        [TestMethod]
        [DataRow("SN0001", "SN0001")]
        [DataRow("SN0001", "sn0001")]
        [DataRow("SN0001", null)]
        [DataRow("SN0001", "")]
        [DataRow(null, null)]
        [DataRow(null, "")]
        public void IsMatchingPort_ShouldReturnTrue_WhenModelMatchesAndSerialMatchesOrIsNotRequested(string portSerial, string wantedSerial)
        {
            // Arrange
            var info = new MozaPortInfo("COM5", 0x346E, 0x1304, portSerial);

            // Act
            bool isMatch = MozaPortLocator.IsMatchingPort(info, 0x346E, 0x1304, wantedSerial);

            // Assert
            Assert.IsTrue(isMatch);
        }

        [TestMethod]
        [DataRow(0x346E, 0x1304, "SN0002")]
        [DataRow(0x346E, 0x1305, "SN0001")]
        [DataRow(0x1B4F, 0x1304, "SN0001")]
        [DataRow(0x346E, 0x1305, null)]
        public void IsMatchingPort_ShouldReturnFalse_WhenModelOrSerialDiffers(int vendorId, int productId, string wantedSerial)
        {
            // Arrange
            var info = new MozaPortInfo("COM5", 0x346E, 0x1304, "SN0001");

            // Act
            bool isMatch = MozaPortLocator.IsMatchingPort(info, vendorId, productId, wantedSerial);

            // Assert
            Assert.IsFalse(isMatch);
        }

        [TestMethod]
        public void IsMatchingPort_ShouldReturnFalse_WhenSerialIsWantedButPortHasNone()
        {
            // Arrange
            var info = new MozaPortInfo("COM5", 0x346E, 0x1304, null);

            // Act
            bool isMatch = MozaPortLocator.IsMatchingPort(info, 0x346E, 0x1304, "SN0001");

            // Assert
            Assert.IsFalse(isMatch);
        }

        #endregion

        #region ParseSerialFromInstanceId

        [TestMethod]
        [DataRow("USB\\VID_346E&PID_1304\\ABC123", "ABC123")]
        [DataRow("usb\\vid_346e&pid_1304\\abc123", "abc123")]
        public void ParseSerialFromInstanceId_ShouldReturnSerial_WhenUsbDeviceNode(string instanceId, string expected)
        {
            // Arrange & Act
            string serial = MozaPortLocator.ParseSerialFromInstanceId(instanceId);

            // Assert
            Assert.AreEqual(expected, serial);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("USB\\VID_346E&PID_1304&MI_00\\6&1A2B3C4D&0&0000")]
        [DataRow("USB\\VID_346E&PID_1304\\5&2F3A4B5C&0&3")]
        [DataRow("HID\\VID_346E&PID_1304&MI_02\\7&ABC&0&0000")]
        [DataRow("USB\\ROOT_HUB30\\4&2B1C3D4E&0&0")]
        [DataRow("ROOT\\PORTS\\0000")]
        public void ParseSerialFromInstanceId_ShouldReturnNull_WhenNoSerialInInstanceId(string instanceId)
        {
            // Arrange & Act
            string serial = MozaPortLocator.ParseSerialFromInstanceId(instanceId);

            // Assert
            Assert.IsNull(serial);
        }

        #endregion
    }
}
