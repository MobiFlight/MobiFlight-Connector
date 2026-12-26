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

        private static int Decode(MidiBoard board, byte value)
        {
            var method = typeof(MidiBoard).GetMethod("EncoderValueToInputEvent", BindingFlags.NonPublic | BindingFlags.Instance)!;
            return (int)method.Invoke(board, new object[] { value })!;
        }

        [TestMethod]
        public void MackieSignMagnitude_DecodesAll128ValuesSymmetrically()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.MackieSignMagnitude, neutral: 0, fastThreshold: 3);

            for (int v = 0; v < 128; v++)
            {
                int actual = Decode(board, (byte)v);
                int mag = v & 0x3F;
                bool isLeft = (v & 0x40) != 0;

                int expected;
                if (mag == 0)
                    expected = 0;
                else if (isLeft)
                    expected = mag >= 3 ? (int)MobiFlightEncoder.InputEvent.LEFT_FAST : (int)MobiFlightEncoder.InputEvent.LEFT;
                else
                    expected = mag >= 3 ? (int)MobiFlightEncoder.InputEvent.RIGHT_FAST : (int)MobiFlightEncoder.InputEvent.RIGHT;

                Assert.AreEqual(expected, actual, $"Mismatch for MIDI value 0x{v:X2}");
            }
        }

        [TestMethod]
        public void TwosComplement_DecodesSignedDeltas()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.TwosComplement, fastThreshold: 3);

            Assert.AreEqual(0, Decode(board, 0));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, Decode(board, 1));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, Decode(board, 2));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT_FAST, Decode(board, 3));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, Decode(board, 127));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, Decode(board, 126));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT_FAST, Decode(board, 125));
        }

        [TestMethod]
        public void Legacy_PreservesHistoricalNeutral64Behavior()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.Legacy, neutral: 64, fastThreshold: 3);

            Assert.AreEqual(0, Decode(board, 64));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT, Decode(board, 65));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.RIGHT_FAST, Decode(board, 67));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT, Decode(board, 63));
            Assert.AreEqual((int)MobiFlightEncoder.InputEvent.LEFT_FAST, Decode(board, 61));
        }
    }
}
