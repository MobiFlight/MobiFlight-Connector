using MobiFlight.Base;
using System;

namespace MobiFlight.BrowserMessages.Incoming.Handler
{
    /// <summary>
    /// Forgets a controller that is not available anymore, with its name and settings (issue #1694).
    /// If it is connected again, it shows up as a new controller.
    /// </summary>
    public class CommandRemoveControllerHandler
    {
        private readonly Func<ExecutionManager> getExecManager;

        public CommandRemoveControllerHandler(Func<ExecutionManager> getExecManager)
        {
            ArgumentNullException.ThrowIfNull(getExecManager);
            this.getExecManager = getExecManager;
        }

        public void Handle(CommandRemoveController message)
        {
            var execManager = getExecManager();
            if (string.IsNullOrEmpty(message?.Serial) || execManager is null) return;

            // A disabled MobiFlight board or port is on the list of ignored ports, and enabling it takes it off
            if (SerialNumber.IsPortSerial(message.Serial) || SerialNumber.IsMobiFlightSerial(message.Serial))
            {
                execManager.SetSerialPortControllerEnabled(message.Serial, true);
            }

            execManager.ControllerSettings.Remove(message.Serial);
            execManager.PublishConnectedDevices();

            Properties.Settings.Default.Save();
            Log.Instance.log($"Controller {message.Serial} removed from the known controllers.", LogSeverity.Info);
        }
    }
}
