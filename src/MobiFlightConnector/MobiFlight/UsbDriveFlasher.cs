using System;
using System.IO;
using System.Linq;

namespace MobiFlight
{
    /// <summary>
    /// Flashes boards that show up as a USB drive in their bootloader, e.g. the Raspberry Pi Pico,
    /// by copying the firmware file onto that drive
    /// </summary>
    public class UsbDriveFlasher : IFirmwareFlasher
    {
        public bool CanFlash(Board board) => board?.UsbDriveSettings is not null;

        public void Flash(MobiFlightModule module, string uploadPort, string firmwarePath)
        {
            // Uses the board's own port: a COM port, or the drive letter of a board that was already in its bootloader
            var port = module.Port;
            var board = module.Board;
            var firmwareName = Path.GetFileName(firmwarePath);
            string message;
            DriveInfo driveInfo;

            if (!File.Exists(firmwarePath))
            {
                message = $"Firmware not found: {firmwarePath}";
                Log.Instance.log(message, LogSeverity.Error);
                throw new FileNotFoundException(message);
            }

            // Flashing can be initiated with either a COM port (for devices that weren't in bootsel mode to begin with
            // and got in that state by having the COM port toggled) or with a drive letter (for devices that were already
            // in bootsel mode when MobiFlight ran.
            // For boards that started as a COM port look up what the drive letter is after the port was toggled.
            if (port.StartsWith("COM"))
            {
                // Issue #1155: Re-use the detection logic used at MobiFlight startup for consistency.
                var boards = MobiFlightCache.FindConnectedUsbDevices();

                if (boards.Count == 0)
                {
                    message = "No mounted USB drives found.";
                    Log.Instance.log(message, LogSeverity.Error);
                    throw new FileNotFoundException(message);
                }

                // FindConnectedUsbDevices returns a list of MobiFlightModuleInfo objects for all connected
                // USB devices. What's needed for flashing however is a single USB drive whose volume label
                // matches the volume label in the .board.json of the device we toggled the COM port on.
                var matchingBoard = boards.Where(b => b.HardwareId == board.UsbDriveSettings.VolumeLabel).FirstOrDefault();

                if (matchingBoard == null)
                {
                    message = $"No mounted USB drives named {board.UsbDriveSettings.VolumeLabel} found.";
                    Log.Instance.log(message, LogSeverity.Error);
                    throw new FileNotFoundException(message);
                }

                // At this point we quite likely have the USB drive we need, and the HardwareId is the drive letter.
                driveInfo = new DriveInfo(matchingBoard.Port);
            }
            // For boards that were already a drive letter just get the drive info based off that.
            else
            {
                try
                {
                    driveInfo = new DriveInfo(port);
                }
                catch
                {
                    message = $"No mounted USB drive letter {port} found.";
                    Log.Instance.log(message, LogSeverity.Error);
                    throw new FileNotFoundException(message);
                }
            }

            // Look for the presence of a file on the drive to confirm it is really a drive that supports flashing via file copy.
            try
            {
                var verificationFile = driveInfo.RootDirectory.GetFiles(board.UsbDriveSettings.VerificationFileName).First();
            }
            catch
            {
                message = $"A mounted USB drive named {board.UsbDriveSettings.VolumeLabel} was found but verification file {board.UsbDriveSettings.VerificationFileName} was not found.";
                Log.Instance.log(message, LogSeverity.Error);
                throw new FileNotFoundException(message);
            }

            // At this point the drive is valid so all that's left is to copy the firmware over. If the file
            // copy succeeds the connected device will automatically reboot itself so there's no need to
            // attempt any kind of reconnect after either. Nice!
            var destination = $"{driveInfo.RootDirectory.FullName}{firmwareName}";
            try
            {
                Log.Instance.log($"Copying {firmwarePath} to {destination}", LogSeverity.Debug);
                File.Copy(firmwarePath, destination);
            }
            catch (Exception e)
            {
                message = $"Unable to copy {firmwarePath} to {destination}: {e.Message}";
                Log.Instance.log(message, LogSeverity.Error);
                throw new Exception(message);
            }
        }
    }
}
