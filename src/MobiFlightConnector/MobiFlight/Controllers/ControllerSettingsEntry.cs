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
        /// The USB vendor id of the board last seen at an ignored port. Together with the product id,
        /// the port is only shown with the board's name while the same kind of board is connected to it.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string VendorId { get; set; }

        /// <summary>
        /// The USB product id of the board last seen at an ignored port.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ProductId { get; set; }
    }
}
