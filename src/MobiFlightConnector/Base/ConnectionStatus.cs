using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MobiFlight.Base
{
    /// <summary>
    /// What MobiFlight sees of a controller. Whether the user wants to use it is stored separately (issue #1694).
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ConnectionStatus
    {
        Detected,
        Disconnected
    }
}
