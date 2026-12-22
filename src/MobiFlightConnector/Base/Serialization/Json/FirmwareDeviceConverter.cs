using MobiFlight.Firmware;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace MobiFlight.Base.Serialization.Json
{
    /// <summary>
    /// Reads a device of a device configuration as the class its type stands for, e.g. "Button"
    /// </summary>
    public class FirmwareDeviceConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(BaseDevice);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var jsonObject = JObject.Load(reader);
            var typeName = (string)jsonObject["Type"];

            var type = Type.GetType($"{typeof(BaseDevice).Namespace}.{typeName}");
            if (type is null || !type.IsSubclassOf(typeof(BaseDevice)))
            {
                throw new NotSupportedException($"Unknown firmware device type: {typeName}");
            }

            var device = Activator.CreateInstance(type);
            serializer.Populate(jsonObject.CreateReader(), device);
            return device;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            // Use default serialization
            throw new NotImplementedException();
        }

        public override bool CanWrite => false;
    }
}
