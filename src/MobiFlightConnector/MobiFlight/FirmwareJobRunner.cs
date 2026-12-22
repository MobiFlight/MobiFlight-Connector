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
        /// <summary>
        /// A job with its steps, kept while it runs or failed, so that it can be tried again.
        /// </summary>
        private sealed class Job
        {
            public string Serial { get; init; }
            public string Name { get; init; }
            public IReadOnlyList<FirmwareJobStep> Steps { get; init; }
            public Func<string> CurrentSerial { get; init; }
            public Action OnSucceeded { get; init; }
            public int SucceededSteps { get; set; }
            public FirmwareJob State { get; set; }
        }

        private readonly ConcurrentDictionary<string, Job> jobs = new();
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
            return jobs.TryGetValue(serial, out var job) ? job.State : null;
        }

        /// <summary>
        /// Runs the steps for the controller with this serial. A failed job is replaced; a running one is left alone.
        /// </summary>
        /// <param name="currentSerial">The serial of the controller after a step, if a step can change it,
        /// e.g. installing the firmware turns "PORT-COM5" into "SN-…". The job moves to that serial before the next step.</param>
        /// <param name="onSucceeded">Called once every step succeeded,
        /// also when that happens on a later try.</param>
        /// <param name="name">The name of the controller when the job starts.</param>
        /// <returns><see langword="true"/> if every step succeeded.</returns>
        public async Task<bool> RunAsync(string serial, IReadOnlyList<FirmwareJobStep> steps, Func<string> currentSerial = null, Action onSucceeded = null, string name = null)
        {
            ArgumentException.ThrowIfNullOrEmpty(serial);
            ArgumentNullException.ThrowIfNull(steps);

            var runningJob = GetJob(serial);
            if (runningJob is not null && !runningJob.Failed)
            {
                Log.Instance.log($"Firmware job for {serial} is still running, skipping the new one.", LogSeverity.Warn);
                return false;
            }

            return await RunJobAsync(serial, new Job { Serial = serial, Name = name, Steps = steps, CurrentSerial = currentSerial, OnSucceeded = onSucceeded });
        }

        /// <summary>
        /// Tries the failed job of the controller with this serial again.
        /// The steps that succeeded before are skipped.
        /// </summary>
        /// <returns><see langword="true"/> if every step succeeded.</returns>
        public async Task<bool> RetryAsync(string serial)
        {
            if (serial is null || !jobs.TryGetValue(serial, out var job) || !job.State.Failed)
            {
                Log.Instance.log($"No failed firmware job for {serial} to try again.", LogSeverity.Warn);
                return false;
            }

            return await RunJobAsync(serial, job);
        }

        private async Task<bool> RunJobAsync(string serial, Job job)
        {
            if (Interlocked.Increment(ref runningJobCount) == 1) onRunningChanged?.Invoke(true);

            try
            {
                return await RunStepsAsync(serial, job);
            }
            finally
            {
                if (Interlocked.Decrement(ref runningJobCount) == 0) onRunningChanged?.Invoke(false);
            }
        }

        private async Task<bool> RunStepsAsync(string serial, Job job)
        {
            var steps = job.Steps;
            for (var index = job.SucceededSteps; index < steps.Count; index++)
            {
                job.State = new FirmwareJob { Serial = job.Serial, Name = job.Name, Step = steps[index].Name, StepNumber = index + 1, StepCount = steps.Count };
                jobs[serial] = job;
                onJobsChanged?.Invoke();

                if (!await RunStepAsync(serial, steps[index]))
                {
                    job.State = job.State with { Failed = true };
                    onJobsChanged?.Invoke();
                    return false;
                }

                job.SucceededSteps = index + 1;
                serial = MoveJob(serial, job.CurrentSerial?.Invoke());
            }

            jobs.TryRemove(serial, out _);
            Log.Instance.log($"Firmware job for {serial} finished.", LogSeverity.Info);
            onJobsChanged?.Invoke();
            job.OnSucceeded?.Invoke();
            return true;
        }

        /// <summary>
        /// Moves the job to the new serial of its controller, if a step changed it.
        /// </summary>
        /// <returns>The serial the job runs for now.</returns>
        private string MoveJob(string serial, string newSerial)
        {
            if (string.IsNullOrEmpty(newSerial) || newSerial == serial) return serial;

            if (jobs.TryRemove(serial, out var job)) jobs[newSerial] = job;
            Log.Instance.log($"Firmware job for {serial} continues for {newSerial}.", LogSeverity.Info);
            return newSerial;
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
