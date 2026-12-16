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
        Disconnected,
        // Another application holds the serial port
        Busy,
        // The serial port opened but the controller did not answer
        NotResponding
    }
}
