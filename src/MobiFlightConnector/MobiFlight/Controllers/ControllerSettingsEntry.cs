namespace MobiFlight.Controllers
{
    /// <summary>
    /// Persisted settings of a single controller. Name and Type are the last known values,
    /// so the controller can be shown while it is disconnected.
    /// </summary>
    public record ControllerSettingsEntry
    {
        public string Name { get; set; }
        public ControllerType Type { get; set; }
        public bool Enabled { get; set; } = true;
    }
}
