using MobiFlight;
using MobiFlight.SimConnectMSFS;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass()]
    public class SimConnectCacheTests
    {
        private const string Code = "(L:LIGHTING_CABIN_1)";

        private readonly List<DirectSimVar> cancellations = [];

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
            var reader = CreateReader();
            var simConnectCache = CreateConnectedCache(reader, null);
            simConnectCache.GetSimVar(Code, out _, out _);
            reader.Receive(DirectSimVarReader.FIRST_ID, 19.999998807907104);

            // Act
            var type = simConnectCache.GetSimVar(Code, out _, out var doubleValue);

            // Assert
            Assert.AreEqual(FSUIPCOffsetType.Float, type);
            Assert.AreEqual(20, doubleValue);
        }

        #region Stop
        [TestMethod()]
        public void Stop_ShouldCancelDirectSimVarsOnUiThread_WhenCalledFromWorkerThread()
        {
            // Arrange
            var uiContext = new ManualSynchronizationContext();
            var simConnectCache = CreateConnectedCache(CreateReader(), uiContext);
            simConnectCache.GetSimVar(Code, out _, out _);

            // Act
            var worker = new Thread(simConnectCache.Stop);
            worker.Start();
            worker.Join();
            var cancelledOnWorkerThread = cancellations.Count;
            uiContext.RunPosted();

            // Assert
            Assert.AreEqual(0, cancelledOnWorkerThread);
            Assert.HasCount(1, cancellations);
        }

        [TestMethod()]
        public void Stop_ShouldCancelDirectSimVarsAtOnce_WhenCalledFromUiThread()
        {
            // Arrange
            var simConnectCache = CreateConnectedCache(CreateReader(), new ManualSynchronizationContext());
            simConnectCache.GetSimVar(Code, out _, out _);

            // Act
            simConnectCache.Stop();

            // Assert
            Assert.HasCount(1, cancellations);
        }
        #endregion

        // The real request loads the native SimConnect library, which crashes the test process at exit.
        private DirectSimVarReader CreateReader() => new(_ => { }, cancellations.Add, TimeProvider.System);

        private static SimConnectCache CreateConnectedCache(DirectSimVarReader reader, SynchronizationContext uiContext)
        {
            var simConnectCache = new SimConnectCache();
            SetField(simConnectCache, "directSimVarReader", reader);
            SetField(simConnectCache, "_wasmConnected", true);

            var previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(uiContext);
            try
            {
                simConnectCache.SetHandle(IntPtr.Zero);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }

            return simConnectCache;
        }

        private static void SetField(SimConnectCache simConnectCache, string name, object value)
        {
            var field = typeof(SimConnectCache).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"{name} field should exist.");
            field.SetValue(simConnectCache, value);
        }

        private class ManualSynchronizationContext : SynchronizationContext
        {
            private readonly Queue<Action> posted = new();

            public override void Post(SendOrPostCallback callback, object state) => posted.Enqueue(() => callback(state));

            public void RunPosted()
            {
                while (posted.TryDequeue(out var action)) action();
            }
        }
    }
}