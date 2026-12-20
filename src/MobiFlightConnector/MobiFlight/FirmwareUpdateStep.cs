using System;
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
        public const string RemoveName = "RemoveFirmware";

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

        /// <summary>
        /// Removes the MobiFlight firmware by flashing the reset firmware of the board definition,
        /// like "Reset board" in the classic controller settings
        /// </summary>
        public static FirmwareJobStep CreateRemove(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(RemoveName, () => RemoveAsync(module, cache));
        }

        private static async Task<bool> RemoveAsync(MobiFlightModule module, MobiFlightCache cache)
        {
            if (!await FlashAsync(module, () => MobiFlightFirmwareUpdater.Reset(module))) return false;

            // The board has no MobiFlight firmware anymore, so it can't be asked for its info.
            // Without the old version and serial it becomes a compatible microcontroller board again.
            var boardDefinitions = BoardDefinitions.GetBoardsByHardwareId(module.HardwareId);
            if (boardDefinitions.Count > 0) module.Board = boardDefinitions[0];
            module.Version = null;
            module.Serial = null;
            module.Name = module.Board.Info.FriendlyName;

            cache.RefreshModule(module);
            return true;
        }

        private static async Task<bool> UpdateAsync(MobiFlightModule module, MobiFlightCache cache)
        {
            if (!await FlashAsync(module, () => MobiFlightFirmwareUpdater.Update(module))) return false;

            return Reconnect(module, cache);
        }

        private static async Task<bool> FlashAsync(MobiFlightModule module, Func<bool> flash)
        {
            // Flashing blocks, so it runs in the background. A flash that times out keeps running, as in the classic settings.
            var flashing = Task.Run(flash);
            var timeout = Task.Delay(module.Board.Connection.TimeoutForFirmwareUpdate);
            if (await Task.WhenAny(flashing, timeout) != flashing)
            {
                Log.Instance.log($"Flashing the firmware of {module.Name} ({module.Port}) timed out.", LogSeverity.Error);
                return false;
            }
            return await flashing;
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
