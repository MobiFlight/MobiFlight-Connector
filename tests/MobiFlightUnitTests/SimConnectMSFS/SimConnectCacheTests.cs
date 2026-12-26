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

        [TestMethod()]
        public void GetSimVar_ShouldRoundDirectValueLikeWasmValue()
        {
            // Arrange
            var simConnectCache = new SimConnectCache();
            var connectedField = typeof(SimConnectCache).GetField(
                "_wasmConnected",
                BindingFlags.NonPublic | BindingFlags.Instance);
            connectedField.SetValue(simConnectCache, true);

            var readerField = typeof(SimConnectCache).GetField(
                "directSimVarReader",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var reader = readerField.GetValue(simConnectCache) as DirectSimVarReader;

            simConnectCache.GetSimVar("(L:LIGHTING_CABIN_1)", out _, out _);
            reader.Receive(DirectSimVarReader.FIRST_ID, 19.999998807907104);

            // Act
            var type = simConnectCache.GetSimVar("(L:LIGHTING_CABIN_1)", out _, out var doubleValue);

            // Assert
            Assert.AreEqual(FSUIPCOffsetType.Float, type);
            Assert.AreEqual(20, doubleValue);
        }
    }
}