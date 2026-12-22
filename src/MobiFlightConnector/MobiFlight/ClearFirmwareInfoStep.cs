using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that turns a board back into a compatible microcontroller board after its firmware
    /// was removed, for boards that keep their port, e.g. a Mega or an Uno. No monitor reports such a board
    /// again, so the job updates the detected boards itself (issue #1694).
    /// </summary>
    public static class ClearFirmwareInfoStep
    {
        public const string Name = "ClearFirmwareInfo";

        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(Name, () =>
            {
                ClearFirmwareInfo(module, cache);
                return Task.FromResult(true);
            });
        }

        internal static void ClearFirmwareInfo(MobiFlightModule module, MobiFlightCache cache)
        {
            // The board has no MobiFlight firmware anymore, so it can't be asked for its info.
            // Without the old version and serial it becomes a compatible microcontroller board again.
            var boardDefinitions = BoardDefinitions.GetBoardsByHardwareId(module.HardwareId);
            if (boardDefinitions.Count > 0) module.Board = boardDefinitions[0];
            module.Version = null;
            module.Serial = null;
            module.Name = module.Board.Info.FriendlyName;

            cache.RefreshModule(module);
        }
    }
}
