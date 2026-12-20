using MobiFlight.Firmware;
using System.Linq;
using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that uploads a device configuration file (.mfmc) to a MobiFlight board,
    /// like opening the file and uploading it in the classic controller settings (issue #1694)
    /// </summary>
    public static class DeviceConfigurationUploadStep
    {
        public const string Name = "UploadDeviceConfiguration";

        /// <param name="module">The board, for its serial once the step runs</param>
        /// <param name="file">The full path of the device configuration file</param>
        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache, string file)
        {
            // Uploading blocks, so it runs in the background
            return new FirmwareJobStep(Name, () => Task.Run(() =>
            {
                // A board that was unplugged and plugged in again has a new connection in the cache
                var connectedModule = cache.GetModuleBySerial(module.Serial);
                if (connectedModule is null)
                {
                    Log.Instance.log($"{module.Name} ({module.Serial}) is not connected.", LogSeverity.Error);
                    return false;
                }

                if (!Upload(connectedModule, Config.LoadFromFile(file))) return false;

                cache.UpdateConnectedModuleName(connectedModule);
                return true;
            }));
        }

        /// <summary>
        /// Uploads the device configuration to the board, then resets the board and reads the configuration back
        /// </summary>
        /// <returns><see langword="true"/> if the board saved the configuration</returns>
        internal static bool Upload(MobiFlightModule module, Config config)
        {
            // Old files have no type
            if (!string.IsNullOrEmpty(config.ModuleType) && config.ModuleType != module.Type)
            {
                Log.Instance.log($"The device configuration for {config.ModuleType} doesn't fit {module.Name} ({module.Type}).", LogSeverity.Error);
                return false;
            }

            // Like the classic controller settings: the multiplexer driver isn't a device of its own, the multiplexer devices carry its pins
            var deviceConfig = new Config();
            deviceConfig.Items.AddRange(config.Items.Where(device => device.Type != DeviceType.MultiplexerDriver));

            var length = string.Join("", deviceConfig.ToInternal(module.Board.Connection.MessageSize)).Length;
            if (length > module.Board.Connection.EEPROMSize)
            {
                Log.Instance.log($"The device configuration for {module.Name} is too long: {length} of {module.Board.Connection.EEPROMSize} characters.", LogSeverity.Error);
                return false;
            }

            if (!string.IsNullOrEmpty(config.ModuleName)) module.Name = config.ModuleName;
            module.Config = deviceConfig;
            var saved = module.SaveConfig();

            // The board applies the configuration after a reset, and reading it back creates the devices
            module.Config = null;
            module.ResetBoard();
            module.LoadConfig();

            if (!saved) Log.Instance.log($"{module.Name} ({module.Port}) didn't save the device configuration.", LogSeverity.Error);
            return saved;
        }
    }
}
