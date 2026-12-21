using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MobiFlight.Base
{
    /// <summary>
    /// A firmware that MobiFlight can install on a compatible microcontroller board, as offered in the install drawer (issue #1694)
    /// </summary>
    public record FirmwareOption
    {
        /// <summary>
        /// The MobiFlight type of the board definition: the firmware, e.g. "MobiFlight Mega"
        /// </summary>
        public string MobiFlightType { get; init; }

        /// <summary>
        /// The friendly name of the board definition: the microcontroller board, e.g. "Arduino Mega 2560"
        /// </summary>
        public string FriendlyName { get; init; }

        /// <summary>
        /// The firmware version that gets installed, e.g. "3.1.4"
        /// </summary>
        public string Version { get; init; }

        /// <summary>
        /// Whether the firmware comes from MobiFlight ("Core"), a partner or the community
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public BoardPartnerLevel PartnerLevel { get; init; }

        /// <summary>
        /// The project of a partner or community firmware, e.g. "CoreFlightTech", with its links;
        /// missing for MobiFlight firmware
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Community Community { get; init; }

        /// <summary>
        /// The picture of the board, e.g. "/Boards/mobiflight_mega.png"; missing if it has none
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ImageUrl { get; init; }

        /// <summary>
        /// The predefined device configurations of the board definition, e.g. the prototyping board;
        /// missing if there are none
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DeviceConfigFile[] DeviceConfigs { get; init; }

        /// <summary>
        /// Whether the firmware starts with one of its device configs instead of an empty one;
        /// missing if it doesn't
        /// </summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool UsesBundledDeviceConfig { get; init; }
    }
}
