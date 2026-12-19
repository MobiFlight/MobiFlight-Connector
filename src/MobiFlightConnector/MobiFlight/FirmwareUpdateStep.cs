using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that updates a MobiFlight board to the latest firmware of its board definition
    /// and connects to it again, like the classic controller settings do (issue #1694)
    /// </summary>
    public static class FirmwareUpdateStep
    {
        public const string Name = "UpdateFirmware";

        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(Name, () => UpdateAsync(module, cache));
        }

        private static async Task<bool> UpdateAsync(MobiFlightModule module, MobiFlightCache cache)
        {
            var arduinoIdePath = Properties.Settings.Default.ArduinoIdePathDefault;
            if (!MobiFlightFirmwareUpdater.IsValidArduinoIdePath(arduinoIdePath))
            {
                Log.Instance.log($"Cannot update the firmware of {module.Name} ({module.Port}): avrdude not found in {arduinoIdePath}.", LogSeverity.Error);
                return false;
            }
            MobiFlightFirmwareUpdater.ArduinoIdePath = arduinoIdePath;

            // Flashing blocks, so it runs in the background. A flash that times out keeps running, as in the classic settings.
            var update = Task.Run(() => MobiFlightFirmwareUpdater.Update(module));
            var timeout = Task.Delay(module.Board.Connection.TimeoutForFirmwareUpdate);
            if (await Task.WhenAny(update, timeout) != update)
            {
                Log.Instance.log($"Firmware update of {module.Name} ({module.Port}) timed out.", LogSeverity.Error);
                return false;
            }
            if (!await update) return false;

            return Reconnect(module, cache);
        }

        private static bool Reconnect(MobiFlightModule module, MobiFlightCache cache)
        {
            if (module.Connect() != ConnectResult.Connected)
            {
                Log.Instance.log($"{module.Name} ({module.Port}) did not respond after the firmware update.", LogSeverity.Error);
                return false;
            }

            var info = module.GetInfo() as MobiFlightModuleInfo;
            module.LoadConfig();

            // Issue 611: a flash that failed leaves a board without MobiFlight firmware, so without a serial
            if (string.IsNullOrEmpty(info?.Serial))
            {
                Log.Instance.log($"{module.Name} ({module.Port}) has no MobiFlight firmware after the update.", LogSeverity.Error);
                return false;
            }

            cache.RefreshModule(module);
            return true;
        }
    }
}
