using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace MobiFlightMoza.Session
{
    public readonly struct MozaPortInfo
    {
        public string PortName { get; }
        public int VendorId { get; }
        public int ProductId { get; }
        public string SerialNumber { get; }

        public MozaPortInfo(string portName, int vendorId, int productId, string serialNumber)
        {
            PortName = portName;
            VendorId = vendorId;
            ProductId = productId;
            SerialNumber = serialNumber;
        }
    }

    /// <summary>
    /// Finds the CDC serial port of a MOZA device by VID/PID - the same
    /// Win32_PnPEntity approach <c>MobiFlight.Monitors.SerialPortMonitor</c> already uses to
    /// find boards. Parsing one entity's fields is split out as a pure function so it's
    /// testable without WMI.
    /// </summary>
    public static class MozaPortLocator
    {
        private static readonly Regex HardwareIdPattern = new(@"VID_(?<vid>[0-9A-Fa-f]{4})&PID_(?<pid>[0-9A-Fa-f]{4})");
        private static readonly Regex PortNamePattern = new(@"\((?<port>COM\d+)\)");

        // A USB device node's instance ID ends in its serial number, e.g. USB\VID_346E&PID_1304\ABC123.
        // Interface nodes (...&MI_00\...) and Windows-generated IDs (6&1a2b3c&0&1) contain '&' after the last '\'.
        private static readonly Regex UsbDeviceInstanceIdPattern = new(@"^USB\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}\\(?<serial>[^\\&]+)$", RegexOptions.IgnoreCase);

        private const string ParentPropertyKey = "DEVPKEY_Device_Parent";

        /// <summary>
        /// Finds every currently-attached serial port whose VID/PID matches, including the
        /// USB serial number of the physical device it belongs to when Windows exposes one.
        /// Returns an empty list - never throws - if WMI itself is unavailable or misbehaves:
        /// this library has no logger to report that to, and an empty result already reads as
        /// "device not found" to every caller.
        /// </summary>
        public static IReadOnlyList<MozaPortInfo> FindPorts(int vendorId, int productId, string serialNumber)
        {
            List<MozaPortInfo> result = [];
            try
            {
                using var searcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_PnPEntity WHERE ClassGuid=\"{4d36e978-e325-11ce-bfc1-08002be10318}\"");
                foreach (ManagementObject queryObj in searcher.Get().Cast<ManagementObject>())
                {
                    string hardwareId = (queryObj["HardwareID"] as string[])?.FirstOrDefault() ?? "";
                    string caption = queryObj["Caption"] as string ?? "";
                    string pnpDeviceId = queryObj["PNPDeviceID"] as string ?? "";
                    string parentInstanceId = GetParentInstanceId(queryObj);

                    bool isMatchingPort = TryParsePnpEntity(hardwareId, caption, pnpDeviceId, parentInstanceId, out var info)
                                          && IsMatchingPort(info, vendorId, productId, serialNumber);
                    if (!isMatchingPort) continue;

                    result.Add(info);
                }
            }
            catch
            {
                return [];
            }
            return result;
        }

        /// <summary>
        /// Reads the parent device's instance ID via Win32_PnPEntity.GetDeviceProperties
        /// (Windows 8+). Returns null if the property is unavailable.
        /// </summary>
        private static string GetParentInstanceId(ManagementObject pnpEntity)
        {
            try
            {
                using var inParams = pnpEntity.GetMethodParameters("GetDeviceProperties");
                inParams["devicePropertyKeys"] = new[] { ParentPropertyKey };
                using var outParams = pnpEntity.InvokeMethod("GetDeviceProperties", inParams, null);
                var properties = outParams?["deviceProperties"] as ManagementBaseObject[];
                return properties?.FirstOrDefault()?["Data"] as string;
            }
            catch (ManagementException)
            {
                // Missing property or method - the port is still usable, just without a serial.
                return null;
            }
        }

        /// <summary>
        /// Matches a parsed port against the wanted device. Without a wanted serial (the device
        /// reports none) any port with the same VID/PID matches, as before serials were used.
        /// Serials compare case-insensitively: Windows may change their case in instance IDs.
        /// </summary>
        internal static bool IsMatchingPort(MozaPortInfo info, int vendorId, int productId, string serialNumber)
        {
            bool isSameModel = info.VendorId == vendorId && info.ProductId == productId;
            if (!isSameModel) return false;
            if (string.IsNullOrEmpty(serialNumber)) return true;

            return string.Equals(info.SerialNumber, serialNumber, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Extracts the USB serial number from a USB device node's instance ID, e.g.
        /// <c>USB\VID_346E&amp;PID_1304\ABC123</c> returns <c>ABC123</c>. Returns null for interface
        /// nodes, non-USB IDs and Windows-generated IDs (devices without a serial number).
        /// </summary>
        internal static string ParseSerialFromInstanceId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;

            var match = UsbDeviceInstanceIdPattern.Match(instanceId);
            return match.Success ? match.Groups["serial"].Value : null;
        }

        /// <summary>
        /// Pure parse of one Win32_PnPEntity's HardwareID/Caption into a port info, with no
        /// WMI involved - the seam that makes this testable.
        /// </summary>
        internal static bool TryParsePnpEntity(string hardwareId, string caption, string pnpDeviceId, string parentInstanceId, out MozaPortInfo info)
        {
            info = default;
            if (string.IsNullOrEmpty(hardwareId) || string.IsNullOrEmpty(caption)) return false;

            var idMatch = HardwareIdPattern.Match(hardwareId);
            if (!idMatch.Success) return false;

            var portMatch = PortNamePattern.Match(caption);
            if (!portMatch.Success) return false;

            // A single-function device's port node is the USB device itself; on a composite
            // device (HID + CDC) the port is an interface node whose parent is the USB device.
            string serialNumber = ParseSerialFromInstanceId(pnpDeviceId)
                                  ?? ParseSerialFromInstanceId(parentInstanceId);

            int vendorId = Convert.ToInt32(idMatch.Groups["vid"].Value, 16);
            int productId = Convert.ToInt32(idMatch.Groups["pid"].Value, 16);
            info = new MozaPortInfo(portMatch.Groups["port"].Value, vendorId, productId, serialNumber);
            return true;
        }
    }
}
