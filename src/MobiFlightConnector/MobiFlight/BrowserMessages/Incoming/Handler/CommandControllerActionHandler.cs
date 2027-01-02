using System;
using System.Threading.Tasks;

namespace MobiFlight.BrowserMessages.Incoming.Handler
{
    /// <summary>
    /// Runs an action on a single controller, e.g. a firmware update (issue #1694)
    /// </summary>
    public class CommandControllerActionHandler
    {
        private readonly Func<ExecutionManager> getExecManager;

        public CommandControllerActionHandler(Func<ExecutionManager> getExecManager)
        {
            ArgumentNullException.ThrowIfNull(getExecManager);
            this.getExecManager = getExecManager;
        }

        public async Task HandleAsync(CommandControllerAction message)
        {
            var execManager = getExecManager();
            if (message is null || execManager is null) return;

            if (string.IsNullOrEmpty(message.Serial))
            {
                Log.Instance.log($"Cannot run {message.Action} on a controller without a serial.", LogSeverity.Error);
                return;
            }

            try
            {
                switch (message.Action)
                {
                    case CommandControllerActionType.updateFirmware:
                        await execManager.UpdateFirmwareAsync(message.Serial);
                        break;
                    case CommandControllerActionType.installFirmware:
                        await execManager.InstallFirmwareAsync(message.Serial, message.MobiFlightType, message.DeviceConfig);
                        break;
                    case CommandControllerActionType.removeFirmware:
                        await execManager.RemoveFirmwareAsync(message.Serial);
                        break;
                    case CommandControllerActionType.retryFirmwareJob:
                        await execManager.RetryFirmwareJobAsync(message.Serial);
                        break;
                    case CommandControllerActionType.uploadDeviceConfiguration:
                        await execManager.UploadDeviceConfigurationAsync(message.Serial, message.Devices);
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to run {message.Action} on controller {message.Serial}: {ex.Message}", LogSeverity.Error);
            }
        }
    }
}
