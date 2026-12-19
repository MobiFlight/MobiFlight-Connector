using System;
using System.IO;

namespace MobiFlight
{
    static class MobiFlightFirmwareUpdater
    {
        public static String AvrPath { get { return "hardware\\tools\\avr"; } }

        public static bool IsValidArduinoIdePath(string path)
        {
            return Directory.Exists(path + "\\" + AvrPath);
        }

        public static bool IsValidFirmwareFilepath(string filepath)
        {
            return File.Exists(filepath);
        }

        /// <summary>
        /// The flasher the board definition asks for (D78), or null if it names none.
        /// </summary>
        internal static IFirmwareFlasher GetFlasher(Board board)
        {
            IFirmwareFlasher[] flashers =
            [
                new AvrDudeFlasher(Properties.Settings.Default.ArduinoIdePathDefault),
                new UsbDriveFlasher()
            ];
            return Array.Find(flashers, flasher => flasher.CanFlash(board));
        }

        public static bool Update(MobiFlightModule module)
        {
            // Checked before the firmware name: a board without flash settings may have no firmware version either
            if (GetFlasher(module.Board) is null)
            {
                LogMissingFlashSettings(module);
                return false;
            }

            var firmwareName = module.Board.Info.GetFirmwareName(module.Board.Info.LatestFirmwareVersion);
            return UpdateFirmware(module, firmwareName);
        }

        public static bool Reset(MobiFlightModule module)
        {
            if (String.IsNullOrEmpty(module.Board.Info.ResetFirmwareFile))
            {
                Log.Instance.log($"Firmware reset requested for {module.Board.Info.MobiFlightType} ({module.Port}) however no reset settings were specified in the board definition file. Module reset skipped.", LogSeverity.Error);
                return false;
            }

            return UpdateFirmware(module, module.Board.Info.ResetFirmwareFile);
        }

        private static void LogMissingFlashSettings(MobiFlightModule module)
        {
            Log.Instance.log($"Firmware update requested for {module.Board.Info.MobiFlightType} ({module.Port}) however no update settings were specified in the board definition file. Module update skipped.", LogSeverity.Error);
        }

        public static bool UpdateFirmware(MobiFlightModule module, String firmwareName)
        {
            var flasher = GetFlasher(module.Board);
            if (flasher is null)
            {
                LogMissingFlashSettings(module);
                return false;
            }

            var uploadPort = string.Empty;

            // Only COM ports get toggled
            if (module.Port.StartsWith("COM"))
            {
                uploadPort = module.InitUploadAndReturnUploadPort();
                if (module.Connected) module.Disconnect();
            }

            try
            {
                var firmwarePath = Path.Combine(Directory.GetCurrentDirectory(), module.Board.BasePath, "firmware", firmwareName);
                flasher.Flash(module, uploadPort, firmwarePath);

                if (module.Board.Connection.DelayAfterFirmwareUpdate > 0)
                {
                    System.Threading.Thread.Sleep(module.Board.Connection.DelayAfterFirmwareUpdate);
                }

                Log.Instance.log($"Firmware update for {module.Board.Info.MobiFlightType} ({module.Port}) completed successfully", LogSeverity.Info);
                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Firmware update for {module.Board.Info.MobiFlightType} ({module.Port}) failed: {ex.Message}", LogSeverity.Error);
                return false;
            }
        }
    }
}
