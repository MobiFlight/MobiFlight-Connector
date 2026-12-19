using System;
using System.Threading.Tasks;

namespace MobiFlight.BrowserMessages.Incoming.Handler
{
    /// <summary>
    /// Starts the firmware update of a MobiFlight controller (issue #1694)
    /// </summary>
    public class CommandUpdateFirmwareHandler
    {
        private readonly Func<ExecutionManager> getExecManager;

        public CommandUpdateFirmwareHandler(Func<ExecutionManager> getExecManager)
        {
            ArgumentNullException.ThrowIfNull(getExecManager);
            this.getExecManager = getExecManager;
        }

        public async Task HandleAsync(CommandUpdateFirmware message)
        {
            var execManager = getExecManager();
            if (message is null || execManager is null) return;

            if (string.IsNullOrEmpty(message.Serial))
            {
                Log.Instance.log("Cannot update the firmware of a controller without a serial.", LogSeverity.Warn);
                return;
            }

            try
            {
                await execManager.UpdateFirmwareAsync(message.Serial);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to update the firmware of controller {message.Serial}: {ex.Message}", LogSeverity.Error);
            }
        }
    }
}
