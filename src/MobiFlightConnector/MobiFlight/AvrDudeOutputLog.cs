using System.Threading;

namespace MobiFlight
{
    /// <summary>
    /// Logs the output of one avrdude run, but only its first lines. A board that is unplugged
    /// while flashing makes avrdude print thousands of lines within a second;
    /// the first ones show the cause.
    /// </summary>
    public class AvrDudeOutputLog
    {
        public const int MaxLines = 50;

        private int lineCount;

        /// <summary>
        /// Logs the line, unless it's empty or the run already logged <see cref="MaxLines"/> lines.
        /// Safe to call from the threads that read the output and the error of avrdude.
        /// </summary>
        public void Add(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (Interlocked.Increment(ref lineCount) > MaxLines) return;

            Log.Instance.log(line, LogSeverity.Debug);
        }

        /// <summary>
        /// Logs how many lines were not logged, if any. Call it once avrdude ended.
        /// </summary>
        public void LogSkippedLines()
        {
            var skippedLines = lineCount - MaxLines;
            if (skippedLines <= 0) return;

            Log.Instance.log($"avrdude printed {skippedLines} more lines that were not logged.", LogSeverity.Debug);
        }
    }
}
