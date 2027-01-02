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
        public void TwosComplement_DecodesAll128Values()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.TwosComplement, fastThreshold: 3);

            for (int v = 0; v < 128; v++)
            {
                bool emitted = TryDecode(board, (byte)v, out int actual);
                int delta = v <= 63 ? v : v - 128;
                if (delta == 0)
                {
                    Assert.IsFalse(emitted, $"Neutral TwosComplement value {v} must not emit");
                    continue;
                }
                Assert.IsTrue(emitted);
                int expected = delta > 0
                    ? (delta >= 3 ? (int)MobiFlightEncoder.InputEvent.RIGHT_FAST : (int)MobiFlightEncoder.InputEvent.RIGHT)
                    : (-delta >= 3 ? (int)MobiFlightEncoder.InputEvent.LEFT_FAST : (int)MobiFlightEncoder.InputEvent.LEFT);
                Assert.AreEqual(expected, actual, $"TwosComplement mismatch at {v}");
            }
        }

        [TestMethod]
        public void Legacy_PreservesHistoricalNeutral64ForAll128Values()
        {
            var board = CreateEncoderBoard(MidiEncoderEncoding.Legacy, neutral: 64, fastThreshold: 3);

            for (int v = 0; v < 128; v++)
            {
                bool emitted = TryDecode(board, (byte)v, out int actual);
                if (v == 64)
                {
                    Assert.IsFalse(emitted, "Neutral Legacy 64 must not emit");
                    continue;
                }
                Assert.IsTrue(emitted);
                int expected = v > 64
                    ? (v >= 67 ? (int)MobiFlightEncoder.InputEvent.RIGHT_FAST : (int)MobiFlightEncoder.InputEvent.RIGHT)
                    : (v <= 61 ? (int)MobiFlightEncoder.InputEvent.LEFT_FAST : (int)MobiFlightEncoder.InputEvent.LEFT);
                Assert.AreEqual(expected, actual, $"Legacy mismatch at {v}");
            }
        }

        [TestMethod]
        public void InvalidOrNonPositiveFastThreshold_FallsBackToDefault3()
        {
            foreach (int bad in new[] { 0, -1, -50 })
            {
                var def = new MidiBoardDefinition
                {
                    InstanceName = "Test",
                    EncoderNeutralPosition = 0,
                    EncoderEncoding = MidiEncoderEncoding.MackieSignMagnitude,
                    EncoderFastThreshold = bad,
                    Inputs = new List<MidiInputDefinition>(),
                    Outputs = new List<MidiOutputDefinition>()
                };
                var board = new MidiBoard(null, null, "Test", def);
                int threshold = (int)typeof(MidiBoard).GetField("EncoderFastThreshold", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(board)!;
                Assert.AreEqual(3, threshold);
            }
        }

        [TestMethod]
        public void JsonSchemaLoading_DeserializesEncoderEncodingAndFastThreshold()
        {
            string tmpDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mf_enc_test_" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tmpDir);
            try
            {
                string jsonPath = System.IO.Path.Combine(tmpDir, "enc.midiboard.json");
                string schemaPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "MidiBoards", "mfmidiboard.schema.json");
                System.IO.File.WriteAllText(jsonPath, @"{
  ""InstanceName"": ""X-TOUCH MINI"",
  ""EncoderNeutralPosition"": 0,
  ""EncoderEncoding"": ""MackieSignMagnitude"",
  ""EncoderFastThreshold"": 4,
  ""Inputs"": [{ ""Label"": ""Encoder %"", ""LabelIds"": [""1""], ""InputType"": ""EndlessKnob"", ""MessageType"": ""CC"", ""MessageChannel"": 1, ""MessageIds"": [16] }]
}");

                bool hadError = false;
                var loaded = MobiFlight.JsonBackedObject.LoadDefinitions<MidiBoardDefinition>(
                    new[] { jsonPath },
                    schemaPath,
                    onSuccess: (_, _) => { },
                    onError: () => hadError = true);

                Assert.IsFalse(hadError);
                Assert.AreEqual(1, loaded.Count);
                Assert.AreEqual(MidiEncoderEncoding.MackieSignMagnitude, loaded[0].EncoderEncoding);
                Assert.AreEqual(4, loaded[0].EncoderFastThreshold);
            }
            finally
            {
                if (System.IO.Directory.Exists(tmpDir))
                    System.IO.Directory.Delete(tmpDir, true);
            }
        }
    }
}
