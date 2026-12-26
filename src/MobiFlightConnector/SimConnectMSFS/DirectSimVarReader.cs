using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MobiFlight.SimConnectMSFS
{
    /// <summary>
    /// Keeps the variables that SimConnect reads without the WASM module.
    /// </summary>
    internal class DirectSimVarReader(Action<DirectSimVar> request, TimeProvider timeProvider)
    {
        /// Far above the ids of the float (4+) and string (10001+) SimVars
        public const uint FIRST_ID = 20000;

        /// SimConnect sends the first value at once. Without one it refused the name or the unit.
        public static readonly TimeSpan FirstValueTimeout = TimeSpan.FromSeconds(2);

        // The value is null if the WASM module must read the code.
        private readonly ConcurrentDictionary<string, DirectSimVar> simVarsByCode = new();
        private readonly ConcurrentDictionary<uint, DirectSimVar> simVarsById = new();
        private uint lastId = FIRST_ID - 1;

        /// <summary>
        /// Requests the variable on the first call. The value is 0 until SimConnect sends one.
        /// </summary>
        /// <returns>False if the WASM module must read the code.</returns>
        public bool TryRead(string code, out float value)
        {
            value = 0;

            if (!simVarsByCode.TryGetValue(code, out var simVar))
            {
                simVar = Add(code);
            }

            if (simVar is null) return false;

            if (simVar.HasValue)
            {
                value = simVar.Value;
                return true;
            }

            var isWaiting = timeProvider.GetElapsedTime(simVar.RequestedAt) < FirstValueTimeout;
            if (isWaiting) return true;

            // A late value still wins, for example after a long loading screen.
            LogFallbackOnce(simVar);
            return false;
        }

        /// <summary>
        /// Stores a value from SimConnect. Ids of cleared variables are ignored.
        /// </summary>
        public void Receive(uint id, double value)
        {
            if (!simVarsById.TryGetValue(id, out var simVar)) return;

            // The WASM module sends float values too, configs compare with these rounded values.
            simVar.Value = (float)value;
        }

        /// <summary>
        /// Forgets all variables and returns them, so that the caller can cancel the requests.
        /// </summary>
        public List<DirectSimVar> Clear()
        {
            var cleared = simVarsById.Values.ToList();
            simVarsByCode.Clear();
            simVarsById.Clear();

            return cleared;
        }

        private static void LogFallbackOnce(DirectSimVar simVar)
        {
            if (simVar.IsFallbackLogged) return;

            simVar.IsFallbackLogged = true;
            Log.Instance.log($"SimConnect sends no value for {simVar.Name} ({simVar.Unit}), the WASM module reads it.", LogSeverity.Info);
        }

        private DirectSimVar Add(string code)
        {
            var simVar = DirectSimVar.Parse(code);

            if (simVar is not null)
            {
                // Ids are not used again, so a late value of a cleared variable cannot reach a new one.
                simVar.Id = Interlocked.Increment(ref lastId);
                simVar.RequestedAt = timeProvider.GetTimestamp();

                // Must come before the request: SimConnect sends the first value only once.
                simVarsById[simVar.Id] = simVar;

                try
                {
                    request(simVar);
                }
                catch
                {
                    simVarsById.TryRemove(simVar.Id, out _);
                    throw;
                }
            }

            simVarsByCode[code] = simVar;
            return simVar;
        }
    }
}
