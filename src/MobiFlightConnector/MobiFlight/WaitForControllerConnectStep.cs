using System;
using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// The firmware job step that waits for a board to come back after flashing, for boards whose port goes
    /// away while they are flashed, e.g. a Pro Micro or a Raspberry Pi Pico. The regular detection finds the
    /// board like any board that gets plugged in, and the job continues with it (issue #1694).
    /// </summary>
    public static class WaitForControllerConnectStep
    {
        public const string Name = "WaitForControllerConnect";

        /// <summary>
        /// Watches for the board from the moment the job is created, because the board can come back
        /// while the step before is still running.
        /// </summary>
        /// <param name="module">The board; gets the serial of the board that came back</param>
        public static FirmwareJobStep Create(MobiFlightModule module, MobiFlightCache cache)
        {
            var connectedBoard = WatchForBoard(
                module.Board.Info.MobiFlightType,
                handler => cache.ModuleConnected += handler,
                handler => cache.ModuleConnected -= handler);

            return new FirmwareJobStep(Name, () => WaitAsync(module, connectedBoard, module.Board.Connection.TimeoutForFirmwareUpdate));
        }

        /// <summary>
        /// Completes with the first detected board that has the MobiFlight firmware of this type
        /// </summary>
        internal static Task<MobiFlightModule> WatchForBoard(string mobiFlightType, Action<EventHandler> subscribe, Action<EventHandler> unsubscribe)
        {
            var connectedBoard = new TaskCompletionSource<MobiFlightModule>(TaskCreationOptions.RunContinuationsAsynchronously);

            void OnModuleConnected(object sender, EventArgs e)
            {
                var isFlashedBoard = sender is MobiFlightModule board && board.HasMfFirmware() && board.Type == mobiFlightType;
                if (!isFlashedBoard) return;

                unsubscribe(OnModuleConnected);
                connectedBoard.TrySetResult((MobiFlightModule)sender);
            }

            subscribe(OnModuleConnected);
            return connectedBoard.Task;
        }

        /// <summary>
        /// Waits for the board. On a timeout the step fails; trying again waits again for the same board.
        /// </summary>
        internal static async Task<bool> WaitAsync(MobiFlightModule module, Task<MobiFlightModule> connectedBoard, int timeout)
        {
            if (await Task.WhenAny(connectedBoard, Task.Delay(timeout)) != connectedBoard)
            {
                Log.Instance.log($"{module.Name} didn't connect again after the firmware was flashed.", LogSeverity.Error);
                return false;
            }

            var board = await connectedBoard;
            module.Serial = board.Serial;
            Log.Instance.log($"{module.Name} connected again as {board.Serial} ({board.Port}).", LogSeverity.Info);
            return true;
        }
    }
}
