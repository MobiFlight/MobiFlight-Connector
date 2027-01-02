using MobiFlight.Firmware;

namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// The user opened a file with a device configuration (issue #1694).
    /// The frontend shows its devices as changes that aren't uploaded yet.
    /// </summary>
    internal class DeviceConfigurationOpened
    {
        /// <summary>
        /// The serial of the controller the file was opened for
        /// </summary>
        public string Serial { get; set; }

        public Config DeviceConfiguration { get; set; }
    }
}
