using MobiFlight.SimConnectMSFS;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass]
    public class DirectSimVarReaderTests
    {
        private const string Code = "(L:LIGHTING_CABIN_1)";

        private readonly List<DirectSimVar> requests = [];
        private readonly List<DirectSimVar> cancellations = [];
        private readonly ManualTimeProvider timeProvider = new();
        private DirectSimVarReader reader;

        [TestInitialize]
        public void Setup()
        {
            reader = new DirectSimVarReader(requests.Add, cancellations.Add, timeProvider);
        }

        #region TryRead
        [TestMethod]
        public void TryRead_ShouldRequestVariableOnce_WhenCalledAgain()
        {
            // Act
            reader.TryRead(Code, out _);
            reader.TryRead(Code, out _);

            // Assert
            Assert.HasCount(1, requests);
            Assert.AreEqual("L:LIGHTING_CABIN_1", requests[0].Name);
        }

        [TestMethod]
        public void TryRead_ShouldReturnFalseWithoutRequest_WhenCodeIsCalculation()
        {
            // Act
            var isDirect = reader.TryRead("(L:LIGHTING_CABIN_1) 100 *", out _);

            // Assert
            Assert.IsFalse(isDirect);
            Assert.IsEmpty(requests);
        }

        [TestMethod]
        public void TryRead_ShouldReturnZero_WhenFirstValueIsPending()
        {
            // Act
            var isDirect = reader.TryRead(Code, out var value);

            // Assert
            Assert.IsTrue(isDirect);
            Assert.AreEqual(0f, value);
        }

        [TestMethod]
        public void TryRead_ShouldReturnReceivedValueAsFloat()
        {
            // Arrange
            reader.TryRead(Code, out _);
            reader.Receive(requests[0].Id, 19.999998807907104);

            // Act
            var isDirect = reader.TryRead(Code, out var value);

            // Assert
            Assert.IsTrue(isDirect);
            Assert.AreEqual((float)19.999998807907104, value);
        }

        [TestMethod]
        public void TryRead_ShouldReturnFirstValue_WhenItArrivesDuringRequest()
        {
            // Arrange
            reader = new DirectSimVarReader(simVar => reader.Receive(simVar.Id, 5), cancellations.Add, timeProvider);

            // Act
            reader.TryRead(Code, out var value);

            // Assert
            Assert.AreEqual(5f, value);
        }
        #endregion

        #region Fallback to the WASM module
        [TestMethod]
        public void TryRead_ShouldReturnFalse_WhenFirstValueTimesOut()
        {
            // Arrange
            reader.TryRead(Code, out _);
            timeProvider.Advance(DirectSimVarReader.FirstValueTimeout);

            // Act
            var isDirect = reader.TryRead(Code, out _);

            // Assert
            Assert.IsFalse(isDirect);
        }

        [TestMethod]
        public void TryRead_ShouldReturnValue_WhenItArrivesAfterTimeout()
        {
            // Arrange
            reader.TryRead(Code, out _);
            timeProvider.Advance(DirectSimVarReader.FirstValueTimeout);
            reader.Receive(requests[0].Id, 20);

            // Act
            var isDirect = reader.TryRead(Code, out var value);

            // Assert
            Assert.IsTrue(isDirect);
            Assert.AreEqual(20f, value);
        }

        [TestMethod]
        public void TryRead_ShouldReturnFalseWithoutNewRequest_WhenRequestThrew()
        {
            // Arrange
            var attempts = 0;
            reader = new DirectSimVarReader(_ => { attempts++; throw new InvalidOperationException(); }, cancellations.Add, timeProvider);

            // Act
            var isDirectFirst = reader.TryRead(Code, out _);
            var isDirectAgain = reader.TryRead(Code, out _);

            // Assert
            Assert.IsFalse(isDirectFirst);
            Assert.IsFalse(isDirectAgain);
            Assert.AreEqual(1, attempts);
        }

        [TestMethod]
        public void TryRead_ShouldRequestAgain_WhenRequestThrewBeforeCancelAll()
        {
            // Arrange
            var attempts = 0;
            reader = new DirectSimVarReader(_ => { attempts++; throw new InvalidOperationException(); }, cancellations.Add, timeProvider);
            reader.TryRead(Code, out _);
            reader.CancelAll();

            // Act
            reader.TryRead(Code, out _);

            // Assert
            Assert.AreEqual(2, attempts);
        }
        #endregion

        #region CancelAll
        [TestMethod]
        public void CancelAll_ShouldCancelRequestedVariablesOnce()
        {
            // Arrange
            reader.TryRead(Code, out _);
            reader.TryRead("(L:LIGHTING_CABIN_1) 100 *", out _);

            // Act
            reader.CancelAll();
            reader.CancelAll();

            // Assert
            Assert.HasCount(1, cancellations);
            Assert.AreSame(requests[0], cancellations[0]);
        }

        [TestMethod]
        public void CancelAll_ShouldCancelOtherVariables_WhenOneThrows()
        {
            // Arrange
            var attempts = 0;
            reader = new DirectSimVarReader(requests.Add, _ => { attempts++; throw new InvalidOperationException(); }, timeProvider);
            reader.TryRead(Code, out _);
            reader.TryRead("(L:LIGHTING_CABIN_2)", out _);

            // Act
            reader.CancelAll();

            // Assert
            Assert.AreEqual(2, attempts);
        }
        #endregion

        #region Clear
        [TestMethod]
        public void Clear_ShouldForgetVariablesWithoutCancel()
        {
            // Arrange
            reader.TryRead(Code, out _);

            // Act
            reader.Clear();
            reader.CancelAll();

            // Assert
            Assert.IsEmpty(cancellations);
        }

        [TestMethod]
        public void Receive_ShouldIgnoreLateValue_WhenVariableWasCleared()
        {
            // Arrange
            reader.TryRead(Code, out _);
            reader.Clear();
            reader.TryRead(Code, out _);

            // Act
            reader.Receive(requests[0].Id, 20);
            reader.TryRead(Code, out var value);

            // Assert
            Assert.HasCount(2, requests);
            Assert.AreNotEqual(requests[0].Id, requests[1].Id);
            Assert.AreEqual(0f, value);
        }
        #endregion

        private class ManualTimeProvider : TimeProvider
        {
            private long timestamp;

            public override long TimestampFrequency => TimeSpan.TicksPerSecond;

            public override long GetTimestamp() => timestamp;

            public void Advance(TimeSpan time) => timestamp += time.Ticks;
        }
    }
}
