using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace MobiFlight.Base.Migration
{
    /// <summary>
    /// v0.11 has the following changes:
    /// - OutputConfigItem: DeviceType and DeviceName are removed.
    ///   The old output dialog kept the data of the type it switched away from,
    ///   so DeviceType is the only record of the user's choice. Stale data of the other type is removed.
    /// </summary>
    public static class V0_11_OutputConfigItemDeviceMigration
    {
        private const string OutputConfigItemType = "OutputConfigItem";
        private const string InputActionDeviceType = "InputAction";

        public static JObject Apply(JObject document)
        {
            var migrated = document.DeepClone() as JObject;

            var migrationCount = 0;
            foreach (var configItem in FindOutputConfigItems(migrated))
            {
                if (!configItem.ContainsKey("DeviceType"))
                    continue;

                RemoveStaleData(configItem);
                configItem.Remove("DeviceType");
                configItem.Remove("DeviceName");
                migrationCount++;
            }

            if (migrationCount > 0)
            {
                Log.Instance.log($"Migrated {migrationCount} output configs to v0.11 format", LogSeverity.Debug);
            }

            return migrated;
        }

        private static void RemoveStaleData(JObject configItem)
        {
            var deviceType = (string)configItem["DeviceType"];

            // Issue 3682: without a type we can't tell which data is stale.
            if (deviceType is null)
                return;

            if (deviceType == InputActionDeviceType)
            {
                // ConfigItemConverter would recreate the Controller from the legacy ModuleSerial
                configItem.Remove("ModuleSerial");
                configItem.Remove("Controller");
                configItem.Remove("Device");
                return;
            }

            configItem.Remove("ButtonInputConfig");
            configItem.Remove("AnalogInputConfig");
        }

        private static List<JObject> FindOutputConfigItems(JObject document)
        {
            var result = new List<JObject>();

            if (document["ConfigFiles"] is not JArray configFiles)
                return result;

            foreach (var configFile in configFiles)
            {
                if (configFile["ConfigItems"] is not JArray configItems)
                    continue;

                foreach (var configItem in configItems)
                {
                    if (configItem is JObject item && item["Type"]?.ToString() == OutputConfigItemType)
                        result.Add(item);
                }
            }

            return result;
        }
    }
}
