namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// A firmware job that changes the serial of the controller finished successfully (issue #1694):
    /// installing the firmware gives the controller its serial, removing it turns the controller back into a port.
    /// The frontend follows the controller from the old serial to the new one.
    /// </summary>
    internal class FirmwareJobFinished
    {
        /// <summary>
        /// The serial the job ran for, e.g. "PORT-COM5"
        /// </summary>
        public string Serial { get; set; }

        /// <summary>
        /// The serial of the controller after the job, e.g. "SN-1a2-b3c" or "PORT-COM5"
        /// </summary>
        public string ControllerSerial { get; set; }

        /// <summary>
        /// The step of the job, e.g. "InstallFirmware" or "RemoveFirmware"
        /// </summary>
        public string Step { get; set; }
    }
}
