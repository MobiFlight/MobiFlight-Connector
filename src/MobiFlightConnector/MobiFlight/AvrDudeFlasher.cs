using System;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading;

namespace MobiFlight
{
    /// <summary>
    /// Flashes boards with avrdude, e.g. Arduino Mega, Uno, Nano and Pro Micro
    /// </summary>
    public class AvrDudeFlasher : IFirmwareFlasher
    {
        /// <summary>
        /// How long to wait for the upload port. A board shows up there about a second after its reset into the
        /// bootloader, and the bootloader of a Pro Micro only stays for about eight seconds.
        /// </summary>
        internal const int UploadPortTimeout = 10_000;

        private readonly string arduinoIdePath;

        /// <param name="arduinoIdePath">The folder that holds avrdude in hardware\tools\avr, e.g. the bundled "Arduino" folder.</param>
        public AvrDudeFlasher(string arduinoIdePath)
        {
            this.arduinoIdePath = arduinoIdePath;
        }

        /// <summary>
        /// Whether avrdude is found in the configured folder.
        /// </summary>
        public bool IsInstalled => MobiFlightFirmwareUpdater.IsValidArduinoIdePath(arduinoIdePath);

        public bool CanFlash(Board board) => board?.AvrDudeSettings is not null;

        public void Flash(MobiFlightModule module, string uploadPort, string firmwarePath)
        {
            if (!IsInstalled)
            {
                var message = $"avrdude not found in {arduinoIdePath}.";
                Log.Instance.log(message, LogSeverity.Error);
                throw new FileNotFoundException(message);
            }

            if (!File.Exists(firmwarePath))
            {
                var message = $"Firmware not found: {firmwarePath}.";
                Log.Instance.log(message, LogSeverity.Error);
                throw new FileNotFoundException(message);
            }

            // The board comes back on its upload port after the reset into the bootloader. The wait is limited,
            // so a board plugged in after the firmware job failed doesn't get flashed anymore.
            if (!WaitForPort(SerialPort.GetPortNames, uploadPort, UploadPortTimeout))
            {
                var message = $"Upload port {uploadPort} didn't show up within {UploadPortTimeout} ms.";
                Log.Instance.log(message, LogSeverity.Error);
                throw new TimeoutException(message);
            }

            Run(uploadPort, module.Board.AvrDudeSettings, firmwarePath);
        }

        /// <summary>
        /// Waits until the port shows up, at most for the timeout.
        /// </summary>
        /// <returns><see langword="true"/> if the port showed up in time.</returns>
        internal static bool WaitForPort(Func<string[]> getPortNames, string port, int timeout)
        {
            var waiting = Stopwatch.StartNew();
            while (!getPortNames().Contains(port))
            {
                if (waiting.ElapsedMilliseconds >= timeout) return false;
                Thread.Sleep(100);
            }
            return true;
        }

        /// <summary>
        /// The avrdude arguments for one attempt at the given baud rate.
        /// </summary>
        internal static string BuildArguments(string avrDudeConfPath, AvrDudeSettings settings, string port, string baudRate, string firmwarePath)
        {
            var attempts = settings.Attempts is not null ? $" -x attempts={settings.Attempts}" : "";
            return $@"-C""{avrDudeConfPath}""{attempts} -p{settings.Device} -c{settings.Programmer} -P{port} -b{baudRate} -D -Uflash:w:""{firmwarePath}"":i";
        }

        private void Run(string port, AvrDudeSettings settings, string firmwarePath)
        {
            var message = "";

            // Process() requires an absolute, rather than relative, path when using UseShellExecute = false
            var avrDudePath = Path.GetFullPath(Path.Combine(arduinoIdePath, MobiFlightFirmwareUpdater.AvrPath));
            var avrDudeConfPath = Path.Combine(avrDudePath, "etc", "avrdude.conf");

            foreach (var baudRate in settings.BaudRates)
            {
                var arguments = BuildArguments(avrDudeConfPath, settings, port, baudRate, firmwarePath);
                var process = new Process();

                // StandardOutput and StandardError can only be captured when UseShellExecute is false
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.WorkingDirectory = avrDudePath;
                process.StartInfo.FileName = Path.Combine(avrDudePath, "bin", "avrdude");
                process.StartInfo.Arguments = arguments;

                // When UseShellExecute is false the CreateNoWindow flag has to be used to hide the window
                process.StartInfo.CreateNoWindow = true;

                // Without setting these to true the output won't get captured
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;

                // Output and Error text is read asynchronously to avoid known deadlock issues. It appears
                // all avrdude output is sent to stderr :(
                var output = new AvrDudeOutputLog();
                process.OutputDataReceived += (sender, args) => output.Add(args.Data);
                process.ErrorDataReceived += (sender, args) => output.Add(args.Data);

                Log.Instance.log($"{process.StartInfo.FileName} {arguments}", LogSeverity.Debug);

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (process.WaitForExit(settings.Timeout))
                {
                    // waits for the last lines of the output, too
                    process.WaitForExit();
                    output.LogSkippedLines();
                    Log.Instance.log($"Firmware upload exit code: {process.ExitCode}.", LogSeverity.Debug);
                    if (process.ExitCode == 0) return;

                    message = $"ExitCode: {process.ExitCode} => Something went wrong when flashing with command \n {process.StartInfo.FileName} {arguments}.";
                }
                else
                {
                    process.Kill();
                    output.LogSkippedLines();
                    message = $"avrdude timed out! Something went wrong when flashing with command \n {process.StartInfo.FileName} {arguments}.";
                }
                Log.Instance.log(message, LogSeverity.Error);
            }

            throw new Exception(message);
        }
    }
}
