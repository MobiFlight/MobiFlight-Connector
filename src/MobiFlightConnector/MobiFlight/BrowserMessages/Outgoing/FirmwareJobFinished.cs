namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// The job that installs the firmware finished successfully (issue #1694). The firmware gives the controller
    /// its serial, so the frontend can follow the controller from its port serial to the new one.
    /// </summary>
    internal class FirmwareJobFinished
    {
        /// <summary>
        /// The serial the job ran for, e.g. "PORT-COM5"
        /// </summary>
        public string Serial { get; set; }

        /// <summary>
        /// The serial of the controller after the job, e.g. "SN-1a2-b3c"
        /// </summary>
        public string ControllerSerial { get; set; }
    }
}
