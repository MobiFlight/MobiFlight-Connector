using Newtonsoft.Json;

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
        /// The predefined device configurations of the board definition, e.g. the prototyping board;
        /// missing if there are none
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DeviceConfigFile[] DeviceConfigs { get; init; }
    }
}
