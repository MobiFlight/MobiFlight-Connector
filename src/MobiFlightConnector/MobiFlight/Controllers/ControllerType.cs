using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MobiFlight.Controllers
{
    /// <summary>
    /// The kind of a controller, matching the frontend's ControllerType
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ControllerType
    {
        Unknown,
        MobiFlight,
        Joystick,
        Midi,
        Arcaze
    }
}
