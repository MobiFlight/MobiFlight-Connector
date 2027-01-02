using System;

namespace MobiFlight.SimConnectMSFS
{
    /// <summary>
    /// Counts the SimConnect slots for the values from the WASM module.
    /// Numbers and texts have separate data areas and must be counted separately.
    /// </summary>
    /// <remarks>Has no SimConnect types: they load the native library, which crashes the test process at exit.</remarks>
    internal class SimVarSlots
    {
        private int numberSlotCount;
        private int textSlotCount;

        /// <summary>Calls <paramref name="addSlot"/> if there is no slot yet for this position (1 is the first).</summary>
        public void EnsureNumberSlot(int position, Action addSlot) => EnsureSlot(ref numberSlotCount, position, addSlot);

        /// <inheritdoc cref="EnsureNumberSlot"/>
        public void EnsureTextSlot(int position, Action addSlot) => EnsureSlot(ref textSlotCount, position, addSlot);

        /// <summary>
        /// Forgets all slots, for a closed connection. SimConnect keeps them after Stop, so Stop must not call this.
        /// </summary>
        public void Clear()
        {
            numberSlotCount = 0;
            textSlotCount = 0;
        }

        private static void EnsureSlot(ref int slotCount, int position, Action addSlot)
        {
            var hasSlot = position <= slotCount;
            if (hasSlot) return;

            addSlot();
            slotCount = position;
        }
    }
}
