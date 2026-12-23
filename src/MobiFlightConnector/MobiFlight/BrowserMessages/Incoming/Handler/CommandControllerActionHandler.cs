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
        private readonly Func<string, string> askForSavePath;

        /// <param name="askForSavePath">Gets the name of the controller and returns the file the user chose, or null if they canceled</param>
        public CommandControllerActionHandler(Func<ExecutionManager> getExecManager, Func<string, string> askForSavePath)
        {
            ArgumentNullException.ThrowIfNull(getExecManager);
            ArgumentNullException.ThrowIfNull(askForSavePath);
            this.getExecManager = getExecManager;
            this.askForSavePath = askForSavePath;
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
                    case CommandControllerActionType.saveDeviceConfiguration:
                        execManager.SaveDeviceConfiguration(message.Serial, message.Devices, askForSavePath);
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
