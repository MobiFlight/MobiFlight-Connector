using MobiFlight.Base;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MobiFlight
{
    /// <summary>
    /// One step of a firmware job, e.g. installing the firmware. Returns whether it succeeded.
    /// </summary>
    public record FirmwareJobStep(string Name, Func<Task<bool>> Run);

    /// <summary>
    /// Runs the steps of a firmware job one after the other, one job per controller (issue #1694).
    /// A step runs only if the step before it succeeded; nothing is rolled back.
    /// </summary>
    public class FirmwareJobRunner
    {
        private readonly ConcurrentDictionary<string, FirmwareJob> jobs = new();
        private readonly Action onJobsChanged;
        private readonly Action<bool> onRunningChanged;
        private int runningJobCount;

        /// <param name="onJobsChanged">Called whenever a job starts a step, fails or ends.</param>
        /// <param name="onRunningChanged">Called with true when the first job starts and with false when the last running job ends.</param>
        public FirmwareJobRunner(Action onJobsChanged, Action<bool> onRunningChanged)
        {
            this.onJobsChanged = onJobsChanged;
            this.onRunningChanged = onRunningChanged;
        }

        /// <summary>
        /// The job that runs or failed on the controller with this serial, or null.
        /// </summary>
        public FirmwareJob GetJob(string serial)
        {
            if (serial is null) return null;
            return jobs.TryGetValue(serial, out var job) ? job : null;
        }

        /// <summary>
        /// Runs the steps for the controller with this serial. A failed job is replaced; a running one is left alone.
        /// </summary>
        /// <returns><see langword="true"/> if every step succeeded.</returns>
        public async Task<bool> RunAsync(string serial, IReadOnlyList<FirmwareJobStep> steps)
        {
            ArgumentException.ThrowIfNullOrEmpty(serial);
            ArgumentNullException.ThrowIfNull(steps);

            var runningJob = GetJob(serial);
            if (runningJob is not null && !runningJob.Failed)
            {
                Log.Instance.log($"Firmware job for {serial} is still running, skipping the new one.", LogSeverity.Warn);
                return false;
            }

            if (Interlocked.Increment(ref runningJobCount) == 1) onRunningChanged?.Invoke(true);

            try
            {
                return await RunStepsAsync(serial, steps);
            }
            finally
            {
                if (Interlocked.Decrement(ref runningJobCount) == 0) onRunningChanged?.Invoke(false);
            }
        }

        private async Task<bool> RunStepsAsync(string serial, IReadOnlyList<FirmwareJobStep> steps)
        {
            for (var index = 0; index < steps.Count; index++)
            {
                var job = new FirmwareJob { Step = steps[index].Name, StepNumber = index + 1, StepCount = steps.Count };
                jobs[serial] = job;
                onJobsChanged?.Invoke();

                if (!await RunStepAsync(serial, steps[index]))
                {
                    jobs[serial] = job with { Failed = true };
                    onJobsChanged?.Invoke();
                    return false;
                }
            }

            jobs.TryRemove(serial, out _);
            Log.Instance.log($"Firmware job for {serial} finished.", LogSeverity.Info);
            onJobsChanged?.Invoke();
            return true;
        }

        private static async Task<bool> RunStepAsync(string serial, FirmwareJobStep step)
        {
            Log.Instance.log($"Firmware job for {serial}: {step.Name} started.", LogSeverity.Info);
            try
            {
                // No ConfigureAwait(false): steps continue on the caller's thread, which is the UI thread for commands
                if (await step.Run()) return true;
                Log.Instance.log($"Firmware job for {serial}: {step.Name} failed.", LogSeverity.Error);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"Firmware job for {serial}: {step.Name} failed: {ex.Message}", LogSeverity.Error);
            }
            return false;
        }
    }
}
