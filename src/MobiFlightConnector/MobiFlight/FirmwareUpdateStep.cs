using System;
using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job steps that flash the latest firmware or the reset firmware of the module's board
    /// definition (issue #1694). They only flash; the steps after them deal with the board that comes back.
    /// </summary>
    public static class FirmwareUpdateStep
    {
        public const string Name = "UpdateFirmware";
        public const string InstallName = "InstallFirmware";
        public const string RemoveName = "RemoveFirmware";

        /// <summary>
        /// Updates a MobiFlight board
        /// </summary>
        public static FirmwareJobStep Create(MobiFlightModule module)
        {
            return new FirmwareJobStep(Name, () => UpdateAsync(module));
        }

        /// <summary>
        /// Installs the firmware on a compatible board. The classic controller settings flash it the same way as an update.
        /// </summary>
        public static FirmwareJobStep CreateInstall(MobiFlightModule module)
        {
            return new FirmwareJobStep(InstallName, () => UpdateAsync(module));
        }

        /// <summary>
        /// Removes the MobiFlight firmware by flashing the reset firmware of the board definition,
        /// like "Reset board" in the classic controller settings
        /// </summary>
        public static FirmwareJobStep CreateRemove(MobiFlightModule module)
        {
            return new FirmwareJobStep(RemoveName, () => RemoveAsync(module));
        }

        private static Task<bool> RemoveAsync(MobiFlightModule module)
        {
            return FlashAsync(module, () => MobiFlightFirmwareUpdater.Reset(module));
        }

        /// <summary>
        /// Whether the board's port goes away while it is flashed. A board that is reset for flashing,
        /// e.g. a Pro Micro or a Pico, flashes in its bootloader and comes back on a port after it.
        /// A board in bootloader mode has the same board definition, so it goes the same way.
        /// </summary>
        public static bool PortGoesAwayWhileFlashing(MobiFlightModule module)
        {
            return module.Board.Connection?.ForceResetOnFirmwareUpdate ?? false;
        }

        private static Task<bool> UpdateAsync(MobiFlightModule module)
        {
            return FlashAsync(module, () => MobiFlightFirmwareUpdater.Update(module));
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
    }
}
