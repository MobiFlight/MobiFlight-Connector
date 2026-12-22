using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using Moq;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlightUnitTests.MobiFlight
{
    [TestClass]
    public class AvrDudeOutputLogTests
    {
        // The output of flashing a Mega with the bundled avrdude
        private static readonly string[] SucceededOutput =
        [
            "",
            "avrdude: AVR device initialized and ready to accept instructions",
            "",
            "Reading | ################################################## | 100% 0.01s",
            "",
            "avrdude: Device signature = 0x1e9801 (probably m2560)",
            "avrdude: reading input file \"C:\\firmware\\mobiflight_mega_3_1_4.hex\"",
            "avrdude: writing flash (27878 bytes):",
            "",
            "Writing | ################################################## | 100% 4.46s",
            "",
            "avrdude: 27878 bytes of flash written",
            "avrdude: verifying flash memory against C:\\firmware\\mobiflight_mega_3_1_4.hex:",
            "",
            "Reading | ################################################## | 100% 3.33s",
            "",
            "avrdude: 27878 bytes of flash verified",
            "",
            "avrdude done.  Thank you.",
            "",
        ];

        // One failed attempt of avrdude after the Mega was unplugged while flashing
        private static readonly string[] UnpluggedAttempt =
        [
            "avrdude: ser_send(): write error: sorry no info avail",
            "avrdude: stk500_send(): failed to send command to serial port",
            "avrdude: ser_recv(): read error: Access is denied.",
            "",
            "",
            "avrdude: stk500v2_ReceiveMessage(): timeout",
        ];

        private List<string> messages;
        private LogSeverity logSeverity;
        private AvrDudeOutputLog output;

        [TestInitialize]
        public void Setup()
        {
            messages = [];
            var appender = new Mock<ILogAppender>();
            appender.Setup(a => a.log(It.IsAny<string>(), It.IsAny<LogSeverity>()))
                .Callback<string, LogSeverity>((message, _) => messages.Add(message));

            logSeverity = Log.Instance.Severity;
            Log.Instance.Enabled = true;
            Log.Instance.Severity = LogSeverity.Debug;
            Log.Instance.ClearAppenders();
            Log.Instance.AddAppender(appender.Object);

            output = new AvrDudeOutputLog();
        }

        [TestCleanup]
        public void TearDown()
        {
            Log.Instance.ClearAppenders();
            Log.Instance.Severity = logSeverity;
            Log.Instance.Enabled = false;
        }

        [TestMethod]
        public void Add_ShouldLogEveryLineButTheEmptyOnes_WhenTheFlashSucceeds()
        {
            // Act
            foreach (var line in SucceededOutput) output.Add(line);
            output.LogSkippedLines();

            // Assert
            Assert.HasCount(11, messages);
            Assert.EndsWith("avrdude: AVR device initialized and ready to accept instructions", messages[0]);
            Assert.EndsWith("avrdude done.  Thank you.", messages[^1]);
        }

        [TestMethod]
        public void Add_ShouldLogOnlyTheFirstLines_WhenTheBoardWasUnpluggedWhileFlashing()
        {
            // Arrange: 100 attempts with 4 lines each that aren't empty
            var lines = Enumerable.Repeat(UnpluggedAttempt, 100).SelectMany(attempt => attempt);

            // Act
            foreach (var line in lines) output.Add(line);
            output.LogSkippedLines();

            // Assert
            Assert.HasCount(AvrDudeOutputLog.MaxLines + 1, messages);
            Assert.EndsWith("avrdude: ser_send(): write error: sorry no info avail", messages[0]);
            Assert.EndsWith("avrdude printed 350 more lines that were not logged.", messages[^1]);
        }

        [TestMethod]
        public void LogSkippedLines_ShouldLogNothing_WhenNoLineWasSkipped()
        {
            // Arrange
            output.Add("avrdude done.  Thank you.");

            // Act
            output.LogSkippedLines();

            // Assert
            Assert.HasCount(1, messages);
        }
    }
}
