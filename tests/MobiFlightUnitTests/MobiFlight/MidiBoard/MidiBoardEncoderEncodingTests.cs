using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MobiFlight.Tests
{
    [TestClass]
    public class MidiBoardEncoderEncodingTests
    {
        private static void SetField(object target, string name, object value)
        {
            typeof(MidiBoard).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);
        }

        private static MidiBoard CreateEncoderBoard(MidiEncoderEncoding encoding, int neutral = 0, int? fastThreshold = null)
        {
            var board = (MidiBoard)RuntimeHelpers.GetUninitializedObject(typeof(MidiBoard));
            SetField(board, "EncoderNeutral", neutral);
            SetField(board, "EncoderEncoding", encoding);
            int threshold = (fastThreshold.HasValue && fastThreshold.Value >= 1) ? fastThreshold.Value : 3;
            SetField(board, "EncoderFastThreshold", threshold);
            SetField(board, "EncoderRightFast", neutral + threshold);
            SetField(board, "EncoderLeftFast", neutral - threshold);
            return board;
        }

        private static bool TryDecode(MidiBoard board, byte value, out int ev)
        {
            var method = typeof(MidiBoard).GetMethod("TryDecodeEncoderValue", BindingFlags.NonPublic | BindingFlags.Instance)!;
            object[] args = new object[] { value, 0 };
            bool res = (bool)method.Invoke(board, args)!;
            ev = (int)args[1];
            return res;
        }

        [TestMethod]
        public void MackieSignMagnitude_DecodesAll128ValuesSymmetrically()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.MackieSignMagnitude, neutral: 0, fastThreshold: 3);

            for (int v = 0; v < 128; v++)
            {
                bool emitted = TryDecode(board, (byte)v, out int actual);
                int mag = v & 0x3F;
                bool isLeft = (v & 0x40) != 0;

                if (mag == 0)
                {
                    Assert.IsFalse(emitted, $"Neutral MIDI value 0x{v:X2} must not emit any event");
                    continue;
                }

                Assert.IsTrue(emitted, $"Non-neutral MIDI value 0x{v:X2} must emit an event");
                int expected = isLeft
                    ? (mag >= 3 ? (int)MobiFlightEncoder.InputEvent.LEFT_FAST : (int)MobiFlightEncoder.InputEvent.LEFT)
                    : (mag >= 3 ? (int)MobiFlightEncoder.InputEvent.RIGHT_FAST : (int)MobiFlightEncoder.InputEvent.RIGHT);

                Assert.AreEqual(expected, actual, $"Mismatch for MIDI value 0x{v:X2}");
            }
        }

        [TestMethod]
        public void TwosComplement_DecodesSignedDeltas()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.TwosComplement, fastThreshold: 3);

            Assert.IsFalse(TryDecode(board, 0, out _));
            Assert.IsTrue(TryDecode(board, 1, out int ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, ev);
            Assert.IsTrue(TryDecode(board, 2, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, ev);
            Assert.IsTrue(TryDecode(board, 3, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT_FAST, ev);
            Assert.IsTrue(TryDecode(board, 127, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, ev);
            Assert.IsTrue(TryDecode(board, 126, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, ev);
            Assert.IsTrue(TryDecode(board, 125, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT_FAST, ev);
            Assert.IsTrue(TryDecode(board, 0x40, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT_FAST, ev);
        }

        [TestMethod]
        public void Legacy_PreservesHistoricalNeutral64Behavior()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.Legacy, neutral: 64, fastThreshold: 3);

            Assert.IsFalse(TryDecode(board, 64, out _));
            Assert.IsTrue(TryDecode(board, 65, out int ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, ev);
            Assert.IsTrue(TryDecode(board, 67, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT_FAST, ev);
            Assert.IsTrue(TryDecode(board, 63, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, ev);
            Assert.IsTrue(TryDecode(board, 61, out ev)); Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT_FAST, ev);
        }
    }
}
