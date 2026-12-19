using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MobiFlight.BrowserMessages.Incoming
{
    public enum CommandControllerActionType
    {
        updateFirmware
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
    }
}
