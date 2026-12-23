namespace MobiFlight.Base
{
    /// <summary>
    /// The firmware of a MobiFlight controller, as shown in the controller list (issue #1694)
    /// </summary>
    public class ControllerFirmware
    {
        /// <summary>
        /// The version the firmware reports, e.g. "2.5.1"
        /// </summary>
        public string Current { get; set; }

        /// <summary>
        /// The latest version for this board, from its board definition
        /// </summary>
        public string Latest { get; set; }

        /// <summary>
        /// Whether MobiFlight can update the firmware to a newer version
        /// </summary>
        public bool UpdateAvailable { get; set; }

        /// <summary>
        /// Whether MobiFlight can remove the firmware, from the board definition
        /// </summary>
        public bool CanResetBoard { get; set; }
    }
}
