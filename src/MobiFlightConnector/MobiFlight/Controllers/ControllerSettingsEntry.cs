using Newtonsoft.Json;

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

        /// <summary>
        /// The port a MobiFlight board was last seen at, e.g. "COM7". Disabling the board ignores this port,
        /// also while the board is disconnected.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Port { get; set; }

        /// <summary>
        /// Optional protocol/variant definition identifier selected for this controller (e.g. Standard vs Mackie Control).
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string DefinitionId { get; set; }
    }
}
