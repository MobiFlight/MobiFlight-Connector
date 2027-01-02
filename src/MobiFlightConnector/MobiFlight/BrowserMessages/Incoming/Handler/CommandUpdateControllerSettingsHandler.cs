using MobiFlight.Base;
using System;

namespace MobiFlight.BrowserMessages.Incoming.Handler
{
    /// <summary>
    /// Enables or disables a controller and restarts the manager it belongs to (issue #1694)
    /// </summary>
    public class CommandUpdateControllerSettingsHandler
    {
        private readonly Func<ExecutionManager> getExecManager;

        public CommandUpdateControllerSettingsHandler(Func<ExecutionManager> getExecManager)
        {
            ArgumentNullException.ThrowIfNull(getExecManager);
            this.getExecManager = getExecManager;
        }

        public void Handle(CommandUpdateControllerSettings message)
        {
            var execManager = getExecManager();
            if (message is null || execManager is null) return;

            if (IsSerialPortController(message.Serial))
            {
                UpdateSerialPortController(execManager, message);
                return;
            }

            if (message.DefinitionId != null && (execManager.IsStarted() || execManager.TestModeIsStarted()))
            {
                Log.Instance.log($"Cannot change protocol variant on {message.Serial} while MobiFlight is running.", LogSeverity.Warn);
                return;
            }

            if (!execManager.ControllerSettings.SetEnabled(message.Serial, message.Enabled))
            {
                Log.Instance.log($"Cannot update settings of unknown controller {message.Serial}.", LogSeverity.Warn);
                return;
            }

            if (message.DefinitionId != null && !execManager.ControllerSettings.SetDefinitionId(message.Serial, message.DefinitionId))
            {
                Log.Instance.log($"Cannot update protocol variant of unknown controller {message.Serial}.", LogSeverity.Warn);
                return;
            }

            Properties.Settings.Default.Save();
            Log.Instance.log($"Controller {message.Serial} {(message.Enabled ? "enabled" : "disabled")}" +
                (message.DefinitionId != null ? $" (variant: '{message.DefinitionId}')" : "") + ".", LogSeverity.Info);

            try
            {
                RestartManagerOf(execManager, message.Serial);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to apply settings of controller {message.Serial}: {ex.Message}", LogSeverity.Error);
            }
        }

        // MobiFlight boards and compatible boards are disabled by ignoring their port
        private static bool IsSerialPortController(string serial)
        {
            return SerialNumber.IsMobiFlightSerial(serial) || SerialNumber.IsPortSerial(serial);
        }

        private static void UpdateSerialPortController(ExecutionManager execManager, CommandUpdateControllerSettings message)
        {
            try
            {
                if (!execManager.SetSerialPortControllerEnabled(message.Serial, message.Enabled))
                {
                    Log.Instance.log($"Cannot find the serial port of controller {message.Serial}.", LogSeverity.Warn);
                    return;
                }

                Properties.Settings.Default.Save();
                Log.Instance.log($"Controller {message.Serial} {(message.Enabled ? "enabled" : "disabled")}.", LogSeverity.Info);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Failed to apply settings of controller {message.Serial}: {ex.Message}", LogSeverity.Error);
            }
        }

        private static void RestartManagerOf(ExecutionManager execManager, string serial)
        {
            if (Joystick.IsJoystickSerial(serial))
            {
                execManager.RestartJoystickManager();
                return;
            }

            if (MidiBoard.IsMidiBoardSerial(serial))
            {
                execManager.RestartMidiBoardManager();
                return;
            }

            execManager.PublishConnectedDevices();
        }
    }
}
