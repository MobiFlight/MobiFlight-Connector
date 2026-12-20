using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MobiFlight.BrowserMessages.Incoming
{
    public enum CommandControllerActionType
    {
        updateFirmware,
        installFirmware,
        removeFirmware,
        retryFirmwareJob
    }

    /// <summary>
    /// An action on a single controller, identified by its serial (issue #1694)
    /// </summary>
    public class CommandControllerAction
    {
        [JsonConverter(typeof(StringEnumConverter))]
        [JsonProperty("action")]
        public CommandControllerActionType Action { get; set; }

        [JsonProperty("serial")]
        public string Serial { get; set; }

        /// <summary>
        /// The MobiFlight type of the firmware to install, e.g. "MobiFlight Mega", only for installFirmware
        /// </summary>
        [JsonProperty("mobiFlightType")]
        public string MobiFlightType { get; set; }

        /// <summary>
        /// The device configuration to upload after the firmware, as the board definition lists it, e.g. "prototyping-board.mega.mfmc".
        /// Only for installFirmware; missing to build your own.
        /// </summary>
        [JsonProperty("deviceConfig")]
        public string DeviceConfig { get; set; }
    }
}
