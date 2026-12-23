using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.Base;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MobiFlightUnitTests.MobiFlight
{
    [TestClass]
    public class FirmwareJobRunnerTests
    {
        private List<string> calls;
        private List<FirmwareJob> publishedJobs;
        private List<bool> runningChanges;
        private FirmwareJobRunner runner;

        [TestInitialize]
        public void Setup()
        {
            calls = [];
            publishedJobs = [];
            runningChanges = [];
            runner = new FirmwareJobRunner(
                () => publishedJobs.Add(runner.GetJob("SN-1")),
                running => runningChanges.Add(running));
        }

        private FirmwareJobStep CreateStep(string name, bool result)
        {
            return new FirmwareJobStep(name, () =>
            {
                calls.Add(name);
                return Task.FromResult(result);
            });
        }

        /// <summary>
        /// A step that fails the first time and succeeds when it's tried again
        /// </summary>
        private FirmwareJobStep CreateStepThatFailsOnce(string name)
        {
            var tries = 0;
            return new FirmwareJobStep(name, () =>
            {
                calls.Add(name);
                return Task.FromResult(++tries > 1);
            });
        }

        #region Steps

        [TestMethod]
        public async Task RunAsync_ShouldRunAllStepsInOrder_WhenEveryStepSucceeds()
        {
            // Arrange
            var steps = new[] { CreateStep("InstallFirmware", true), CreateStep("UploadDeviceConfiguration", true) };

            // Act
            var result = await runner.RunAsync("SN-1", steps);

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.AreEqual(new[] { "InstallFirmware", "UploadDeviceConfiguration" }, calls);
        }

        [TestMethod]
        public async Task RunAsync_ShouldSkipTheNextSteps_WhenAStepFails()
        {
            // Arrange
            var steps = new[] { CreateStep("InstallFirmware", false), CreateStep("UploadDeviceConfiguration", true) };

            // Act
            var result = await runner.RunAsync("SN-1", steps);

            // Assert
            Assert.IsFalse(result);
            CollectionAssert.AreEqual(new[] { "InstallFirmware" }, calls);
        }

        [TestMethod]
        public async Task RunAsync_ShouldFail_WhenAStepThrows()
        {
            // Arrange
            var steps = new[] { new FirmwareJobStep("UpdateFirmware", () => throw new InvalidOperationException("avrdude crashed")) };

            // Act
            var result = await runner.RunAsync("SN-1", steps);

            // Assert
            Assert.IsFalse(result);
            Assert.IsTrue(runner.GetJob("SN-1").Failed);
        }

        [TestMethod]
        public async Task RunAsync_ShouldCallOnSucceeded_WhenEveryStepSucceeds()
        {
            // Arrange
            var succeeded = 0;

            // Act
            await runner.RunAsync("SN-1", [CreateStep("UpdateFirmware", true)], onSucceeded: () => succeeded++);

            // Assert
            Assert.AreEqual(1, succeeded);
        }

        [TestMethod]
        public async Task RunAsync_ShouldNotCallOnSucceeded_WhenAStepFails()
        {
            // Arrange
            var succeeded = 0;

            // Act
            await runner.RunAsync("SN-1", [CreateStep("UpdateFirmware", false)], onSucceeded: () => succeeded++);

            // Assert
            Assert.AreEqual(0, succeeded);
        }

        #endregion

        #region Job state

        [TestMethod]
        public async Task RunAsync_ShouldPublishEveryStepAndRemoveTheJob_WhenTheJobSucceeds()
        {
            // Arrange
            var steps = new[] { CreateStep("InstallFirmware", true), CreateStep("UploadDeviceConfiguration", true) };

            // Act
            await runner.RunAsync("SN-1", steps);

            // Assert
            Assert.HasCount(3, publishedJobs);
            Assert.AreEqual(new FirmwareJob { Serial = "SN-1", Step = "InstallFirmware", StepNumber = 1, StepCount = 2 }, publishedJobs[0]);
            Assert.AreEqual(new FirmwareJob { Serial = "SN-1", Step = "UploadDeviceConfiguration", StepNumber = 2, StepCount = 2 }, publishedJobs[1]);
            Assert.IsNull(publishedJobs[2]);
            Assert.IsNull(runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RunAsync_ShouldKeepTheFailedStep_WhenAStepFails()
        {
            // Arrange
            var steps = new[] { CreateStep("InstallFirmware", true), CreateStep("UploadDeviceConfiguration", false) };

            // Act
            await runner.RunAsync("SN-1", steps);

            // Assert
            var expected = new FirmwareJob { Serial = "SN-1", Step = "UploadDeviceConfiguration", StepNumber = 2, StepCount = 2, Failed = true };
            Assert.AreEqual(expected, runner.GetJob("SN-1"));
            Assert.AreEqual(expected, publishedJobs[^1]);
        }

        [TestMethod]
        public async Task RunAsync_ShouldMoveTheJobToTheNewSerial_WhenAStepChangedTheSerial()
        {
            // Arrange
            string controllerSerial = null;
            FirmwareJob jobOfThePort = null;
            FirmwareJob jobOfTheController = null;
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                // the firmware gives the board its serial
                controllerSerial = "SN-1";
                return Task.FromResult(true);
            });
            var uploadDeviceConfiguration = new FirmwareJobStep("UploadDeviceConfiguration", () =>
            {
                jobOfThePort = runner.GetJob("PORT-COM5");
                jobOfTheController = runner.GetJob("SN-1");
                return Task.FromResult(true);
            });

            // Act
            var result = await runner.RunAsync("PORT-COM5", [installFirmware, uploadDeviceConfiguration], () => controllerSerial);

            // Assert
            Assert.IsTrue(result);
            Assert.IsNull(jobOfThePort);
            Assert.AreEqual(new FirmwareJob { Serial = "PORT-COM5", Step = "UploadDeviceConfiguration", StepNumber = 2, StepCount = 2 }, jobOfTheController);
            Assert.IsNull(runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RunAsync_ShouldKeepTheNameOfTheController_WhenTheJobMovesToTheNewSerial()
        {
            // Arrange
            string controllerSerial = null;
            FirmwareJob jobOfTheController = null;
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                controllerSerial = "SN-1";
                return Task.FromResult(true);
            });
            var uploadDeviceConfiguration = new FirmwareJobStep("UploadDeviceConfiguration", () =>
            {
                jobOfTheController = runner.GetJob("SN-1");
                return Task.FromResult(true);
            });

            // Act
            await runner.RunAsync("PORT-COM5", [installFirmware, uploadDeviceConfiguration], () => controllerSerial, name: "Arduino Mega 2560");

            // Assert
            Assert.AreEqual("Arduino Mega 2560", jobOfTheController.Name);
        }

        [TestMethod]
        public async Task RunAsync_ShouldKeepTheFailedStepOnTheNewSerial_WhenAStepFailsAfterTheSerialChanged()
        {
            // Arrange
            string controllerSerial = null;
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                controllerSerial = "SN-1";
                return Task.FromResult(true);
            });

            // Act
            await runner.RunAsync("PORT-COM5", [installFirmware, CreateStep("UploadDeviceConfiguration", false)], () => controllerSerial);

            // Assert
            Assert.IsNull(runner.GetJob("PORT-COM5"));
            Assert.AreEqual(
                new FirmwareJob { Serial = "PORT-COM5", Step = "UploadDeviceConfiguration", StepNumber = 2, StepCount = 2, Failed = true },
                runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RunAsync_ShouldReplaceTheFailedJob_WhenANewJobStarts()
        {
            // Arrange
            await runner.RunAsync("SN-1", [CreateStep("UpdateFirmware", false)]);

            // Act
            var result = await runner.RunAsync("SN-1", [CreateStep("UpdateFirmware", true)]);

            // Assert
            Assert.IsTrue(result);
            Assert.IsNull(runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RunAsync_ShouldSkipTheNewJob_WhenAJobRunsForTheSameController()
        {
            // Arrange
            var firstStep = new TaskCompletionSource<bool>();
            var firstJob = runner.RunAsync("SN-1", [new FirmwareJobStep("UpdateFirmware", () => firstStep.Task)]);

            // Act
            var result = await runner.RunAsync("SN-1", [CreateStep("UpdateFirmware", true)]);
            firstStep.SetResult(true);
            await firstJob;

            // Assert
            Assert.IsFalse(result);
            Assert.IsEmpty(calls);
        }

        [TestMethod]
        public void GetJob_ShouldReturnNull_WhenNoJobRanForTheController()
        {
            // Act
            var job = runner.GetJob("SN-UNKNOWN");

            // Assert
            Assert.IsNull(job);
        }

        #endregion

        #region Try again

        [TestMethod]
        public async Task RetryAsync_ShouldRunOnlyTheStepsThatDidNotSucceed_WhenTheFailedJobIsTriedAgain()
        {
            // Arrange
            var succeeded = 0;
            var steps = new[] { CreateStep("InstallFirmware", true), CreateStepThatFailsOnce("UploadDeviceConfiguration") };
            await runner.RunAsync("SN-1", steps, onSucceeded: () => succeeded++);
            calls.Clear();

            // Act
            var result = await runner.RetryAsync("SN-1");

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.AreEqual(new[] { "UploadDeviceConfiguration" }, calls);
            Assert.AreEqual(1, succeeded);
            Assert.IsNull(runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RetryAsync_ShouldContinueOnTheNewSerial_WhenTheJobFailedAfterTheSerialChanged()
        {
            // Arrange
            string controllerSerial = null;
            var succeeded = 0;
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                controllerSerial = "SN-1";
                return Task.FromResult(true);
            });
            var steps = new[] { installFirmware, CreateStepThatFailsOnce("UploadDeviceConfiguration") };
            await runner.RunAsync("PORT-COM5", steps, () => controllerSerial, () => succeeded++);

            // Act
            var result = await runner.RetryAsync("SN-1");

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(1, succeeded);
            Assert.IsNull(runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RetryAsync_ShouldKeepTheFailedStep_WhenTheStepFailsAgain()
        {
            // Arrange
            var succeeded = 0;
            var steps = new[] { CreateStep("InstallFirmware", true), CreateStep("UploadDeviceConfiguration", false) };
            await runner.RunAsync("SN-1", steps, onSucceeded: () => succeeded++);

            // Act
            var result = await runner.RetryAsync("SN-1");

            // Assert
            Assert.IsFalse(result);
            Assert.AreEqual(0, succeeded);
            Assert.AreEqual(
                new FirmwareJob { Serial = "SN-1", Step = "UploadDeviceConfiguration", StepNumber = 2, StepCount = 2, Failed = true },
                runner.GetJob("SN-1"));
        }

        [TestMethod]
        public async Task RetryAsync_ShouldDoNothing_WhenTheControllerHasNoFailedJob()
        {
            // Act
            var result = await runner.RetryAsync("SN-UNKNOWN");

            // Assert
            Assert.IsFalse(result);
            Assert.IsEmpty(runningChanges);
        }

        [TestMethod]
        public async Task RetryAsync_ShouldLeaveTheJobAlone_WhenTheJobStillRuns()
        {
            // Arrange
            var firstStep = new TaskCompletionSource<bool>();
            var job = runner.RunAsync("SN-1", [new FirmwareJobStep("UpdateFirmware", () => firstStep.Task)]);

            // Act
            var result = await runner.RetryAsync("SN-1");
            firstStep.SetResult(true);
            await job;

            // Assert
            Assert.IsFalse(result);
            CollectionAssert.AreEqual(new[] { true, false }, runningChanges);
        }

        [TestMethod]
        public async Task RetryAsync_ShouldReportRunning_WhileTheJobIsTriedAgain()
        {
            // Arrange
            await runner.RunAsync("SN-1", [CreateStepThatFailsOnce("UpdateFirmware")]);

            // Act
            await runner.RetryAsync("SN-1");

            // Assert
            CollectionAssert.AreEqual(new[] { true, false, true, false }, runningChanges);
        }

        #endregion

        #region Running jobs

        [TestMethod]
        public async Task RunAsync_ShouldReportRunningOnlyForTheFirstAndLastJob_WhenJobsOverlap()
        {
            // Arrange
            var firstStep = new TaskCompletionSource<bool>();
            var secondStep = new TaskCompletionSource<bool>();

            // Act
            var firstJob = runner.RunAsync("SN-1", [new FirmwareJobStep("UpdateFirmware", () => firstStep.Task)]);
            var secondJob = runner.RunAsync("SN-2", [new FirmwareJobStep("UpdateFirmware", () => secondStep.Task)]);
            firstStep.SetResult(true);
            await firstJob;
            var changesWhileSecondRuns = runningChanges.ToArray();
            secondStep.SetResult(false);
            await secondJob;

            // Assert
            CollectionAssert.AreEqual(new[] { true }, changesWhileSecondRuns);
            CollectionAssert.AreEqual(new[] { true, false }, runningChanges);
        }

        #endregion
    }
}
