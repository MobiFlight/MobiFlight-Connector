namespace MobiFlight.Base
{
    /// <summary>
    /// The firmware job of a controller, as shown in the controller list (issue #1694)
    /// </summary>
    public record FirmwareJob
    {
        /// <summary>
        /// The step that runs or failed, e.g. "UpdateFirmware"
        /// </summary>
        public string Step { get; init; }

        /// <summary>
        /// The number of that step, starting at 1
        /// </summary>
        public int StepNumber { get; init; }

        /// <summary>
        /// The number of steps of the job
        /// </summary>
        public int StepCount { get; init; }

        /// <summary>
        /// Whether the step failed. A failed job stays until the user tries again.
        /// </summary>
        public bool Failed { get; init; }
    }
}
