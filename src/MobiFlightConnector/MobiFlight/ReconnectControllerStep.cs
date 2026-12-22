using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that connects to a board again after flashing, for boards that keep their port,
    /// e.g. a Mega or an Uno. No monitor reports such a board again, so the job reads its new firmware and
    /// serial itself and updates the detected boards, like the classic controller settings do (issue #1694).
    /// </summary>
    public static class ReconnectControllerStep
    {
        public const string Name = "ReconnectController";

        /// <param name="module">The board; gets the serial of its new firmware</param>
        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache)
        {
            return new FirmwareJobStep(Name, () => Task.Run(() => Reconnect(module, cache)));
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
