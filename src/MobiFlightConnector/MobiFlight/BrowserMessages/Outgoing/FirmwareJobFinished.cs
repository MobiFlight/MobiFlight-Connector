namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// A firmware job finished successfully (issue #1694).
    /// Installing the firmware gives the controller its serial, removing it turns the controller back into a port:
    /// the frontend follows the controller from the old serial to the new one. Updating keeps the serial.
    /// </summary>
    internal class FirmwareJobFinished
    {
        /// <summary>
        /// The serial the job ran for, e.g. "PORT-COM5"
        /// </summary>
        public string Serial { get; set; }

        /// <summary>
        /// The serial of the controller after the job, e.g. "SN-1a2-b3c" or "PORT-COM5", the same as Serial after an update
        /// </summary>
        public string ControllerSerial { get; set; }

        /// <summary>
        /// The last step of the job: "UpdateFirmware", "InstallFirmware", "RemoveFirmware",
        /// or "UploadDeviceConfiguration" after installing the firmware
        /// </summary>
        public string Step { get; set; }
    }
}
