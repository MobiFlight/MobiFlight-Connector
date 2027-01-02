using MobiFlight.SimConnectMSFS;
using System;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass()]
    public class SimVarSlotsTests
    {
        private readonly SimVarSlots slots = new();
        private int addedNumberSlots;
        private int addedTextSlots;

        #region Runs on the same connection
        [TestMethod()]
        public void EnsureTextSlot_ShouldAddSlotForEachText_WhenManyNumbersWereReadBefore()
        {
            // Arrange
            Run(numbers: 200, texts: 1);

            // Act
            Run(numbers: 1, texts: 5);

            // Assert
            Assert.AreEqual(200, addedNumberSlots);
            Assert.AreEqual(5, addedTextSlots);
        }

        [TestMethod()]
        public void EnsureTextSlot_ShouldAddSlot_WhenRunHasNoNumbers()
        {
            // Arrange
            Run(numbers: 1, texts: 0);

            // Act
            Run(numbers: 0, texts: 1);

            // Assert
            Assert.AreEqual(1, addedTextSlots);
        }

        [TestMethod()]
        public void EnsureNumberSlot_ShouldAddSlotForEachNumber_WhenManyTextsWereReadBefore()
        {
            // Arrange
            Run(numbers: 1, texts: 5);

            // Act
            Run(numbers: 6, texts: 0);

            // Assert
            Assert.AreEqual(6, addedNumberSlots);
            Assert.AreEqual(5, addedTextSlots);
        }

        [TestMethod()]
        public void EnsureSlot_ShouldUseSlotsAgain_WhenSameVariablesAreReadAgain()
        {
            // Arrange
            Run(numbers: 3, texts: 2);

            // Act
            Run(numbers: 3, texts: 2);

            // Assert
            Assert.AreEqual(3, addedNumberSlots);
            Assert.AreEqual(2, addedTextSlots);
        }
        #endregion

        [TestMethod()]
        public void Clear_ShouldForgetAllSlots()
        {
            // Arrange
            Run(numbers: 3, texts: 2);

            // Act
            slots.Clear();
            Run(numbers: 3, texts: 2);

            // Assert
            Assert.AreEqual(6, addedNumberSlots);
            Assert.AreEqual(4, addedTextSlots);
        }

        [TestMethod()]
        public void EnsureNumberSlot_ShouldTryAgain_WhenAddSlotThrows()
        {
            // Arrange
            Assert.ThrowsExactly<InvalidOperationException>(
                () => slots.EnsureNumberSlot(1, () => throw new InvalidOperationException()));

            // Act
            Run(numbers: 1, texts: 0);

            // Assert
            Assert.AreEqual(1, addedNumberSlots);
        }

        // The positions start at 1 again in each run, as in SimConnectCache after Stop().
        private void Run(int numbers, int texts)
        {
            for (var position = 1; position <= numbers; position++)
            {
                slots.EnsureNumberSlot(position, () => addedNumberSlots++);
            }

            for (var position = 1; position <= texts; position++)
            {
                slots.EnsureTextSlot(position, () => addedTextSlots++);
            }
        }
    }
}
