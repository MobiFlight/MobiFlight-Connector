using MobiFlight;
using MobiFlight.SimConnectMSFS;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass()]
    public class SimConnectCacheTests
    {
        #region Slots for numbers and texts

        [TestMethod()]
        public void GetSimVar_ShouldAddSlotForEachText_WhenManyNumbersWereReadBefore()
        {
            // Arrange
            var simConnectCache = CreateConnectedCache();
            ReadNumbers(simConnectCache, 200);
            ReadTexts(simConnectCache, 1);
            simConnectCache.Stop();

            // Act
            ReadNumbers(simConnectCache, 1);
            ReadTexts(simConnectCache, 5);

            // Assert
            Assert.AreEqual(200, simConnectCache.FloatSlotCount);
            Assert.AreEqual(5, simConnectCache.StringSlotCount);
        }

        [TestMethod()]
        public void GetSimVar_ShouldAddSlotForEachNumber_WhenManyTextsWereReadBefore()
        {
            // Arrange
            var simConnectCache = CreateConnectedCache();
            ReadNumbers(simConnectCache, 1);
            ReadTexts(simConnectCache, 5);
            simConnectCache.Stop();

            // Act
            ReadNumbers(simConnectCache, 6);

            // Assert
            Assert.AreEqual(6, simConnectCache.FloatSlotCount);
            Assert.AreEqual(5, simConnectCache.StringSlotCount);
        }

        [TestMethod()]
        public void GetSimVar_ShouldUseSlotsAgain_WhenSameVariablesAreReadAfterStop()
        {
            // Arrange
            var simConnectCache = CreateConnectedCache();
            ReadNumbers(simConnectCache, 3);
            ReadTexts(simConnectCache, 2);
            simConnectCache.Stop();

            // Act
            ReadNumbers(simConnectCache, 3);
            ReadTexts(simConnectCache, 2);

            // Assert
            Assert.AreEqual(3, simConnectCache.FloatSlotCount);
            Assert.AreEqual(2, simConnectCache.StringSlotCount);
        }

        [TestMethod()]
        public void Disconnect_ShouldForgetAllSlots()
        {
            // Arrange
            var simConnectCache = CreateConnectedCache();
            ReadNumbers(simConnectCache, 3);
            ReadTexts(simConnectCache, 2);

            // Act
            simConnectCache.Disconnect();

            // Assert
            Assert.AreEqual(0, simConnectCache.FloatSlotCount);
            Assert.AreEqual(0, simConnectCache.StringSlotCount);
        }

        private static SimConnectCache CreateConnectedCache()
        {
            var simConnectCache = new SimConnectCache();
            var connectedField = typeof(SimConnectCache).GetField(
                "_wasmConnected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            connectedField.SetValue(simConnectCache, true);

            return simConnectCache;
        }

        // A calculation, because only the WASM module can read it.
        private static void ReadNumbers(SimConnectCache simConnectCache, int count)
        {
            for (var i = 1; i <= count; i++)
            {
                simConnectCache.GetSimVar($"(L:NUMBER_{i}) 1 +", out _, out _);
            }
        }

        private static void ReadTexts(SimConnectCache simConnectCache, int count)
        {
            for (var i = 1; i <= count; i++)
            {
                simConnectCache.GetSimVar($"(A:NAV IDENT:{i}, String)", out _, out _);
            }
        }

        #endregion

        [TestMethod()]
        public void GetSimVar_ReturnsFloatAsDoubleCorrectly()
        {
            // Arrange
            var simConnectCache = new SimConnectCache();
            var simVar = new SimVar { ID = 1, Name = "TestVar", Data = 123.456f };

            // Mark the module as connected so Stop() enters the device loop.
            var connectedField = typeof(SimConnectCache).GetField(
                "_wasmConnected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(connectedField, "connected field should exist.");
            connectedField.SetValue(simConnectCache, true);

            var simVarsField = typeof(SimConnectCache).GetField(
                "SimVars",
                BindingFlags.NonPublic | BindingFlags.Instance);
            (simVarsField.GetValue(simConnectCache) as List<SimVar>).Add(simVar);

            // Act
            var result = simConnectCache.GetSimVar("TestVar", out var stringValue, out var doubleValue);

            // Assert
            Assert.AreEqual(123.456, doubleValue, "The double value should match the float value.");
        }
    }
}