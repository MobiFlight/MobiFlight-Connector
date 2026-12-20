using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that flashes the latest firmware of the module's board definition
    /// and connects to the board again, like the classic controller settings do (issue #1694)
    /// </summary>
    public static class FirmwareUpdateStep
    {
        public const string Name = "UpdateFirmware";
        public const string InstallName = "InstallFirmware";

        /// <summary>
        /// Updates a MobiFlight board
        /// </summary>
        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(Name, () => UpdateAsync(module, cache));
        }

        /// <summary>
        /// Installs the firmware on a compatible board. The classic controller settings flash it the same way as an update.
        /// </summary>
        public static FirmwareJobStep CreateInstall(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(InstallName, () => UpdateAsync(module, cache));
        }

        private static async Task<bool> UpdateAsync(MobiFlightModule module, MobiFlightCache cache)
        {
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
