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

            execManager.ControllerSettings.Remove(message.Serial);
            Properties.Settings.Default.Save();
            Log.Instance.log($"Controller {message.Serial} removed from the known controllers.", LogSeverity.Info);

            execManager.PublishConnectedDevices();
        }
    }
}
