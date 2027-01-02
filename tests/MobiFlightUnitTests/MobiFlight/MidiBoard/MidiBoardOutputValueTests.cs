using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MobiFlight.Tests
{
    [TestClass]
    public class MidiBoardOutputValueTests
    {
        private static void SetField(object target, string name, object value)
        {
            typeof(MidiBoard).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);
        }

        private static MidiBoard CreateBoardWithRingOutput(out Dictionary<string, MidiBoardOutputDevice> outputs)
        {
            outputs = new Dictionary<string, MidiBoardOutputDevice>
            {
                ["LED Ring Encoder 1"] = new MidiBoardOutputDevice
                {
                    Name = "LED Ring Encoder 1",
                    Label = "LED Ring Encoder 1",
                    MessageType = MidiMessageType.CC,
                    Channel = 1,
                    Id = 48,
                    ValueOn = 27,
                    ValueOff = 0
                }
            };
            var board = (MidiBoard)RuntimeHelpers.GetUninitializedObject(typeof(MidiBoard));
            SetField(board, "Inputs", new Dictionary<string, MidiBoardDevice>());
            SetField(board, "Outputs", outputs);
            SetField(board, "LatestDeviceAnalogInputValue", new Dictionary<string, InputEventArgs>());
            SetField(board, "name", "TestBoard");
            SetField(board, "serial", "MI-TestSerial");
            return board;
        }

        [TestMethod]
        public void SetOutputDeviceValue_SetsRawValueModeAndClampsTo127()
        {
            var board = CreateBoardWithRingOutput(out var outputs);

            board.SetOutputDeviceValue("LED Ring Encoder 1", 38);
            Assert.IsTrue(outputs["LED Ring Encoder 1"].RawValueMode);
            Assert.AreEqual((byte)38, outputs["LED Ring Encoder 1"].State);
            Assert.IsTrue(outputs["LED Ring Encoder 1"].IsActive);

            board.SetOutputDeviceValue("LED Ring Encoder 1", 200);
            Assert.AreEqual((byte)127, outputs["LED Ring Encoder 1"].State);

            board.SetOutputDeviceState("LED Ring Encoder 1", 1);
            Assert.IsFalse(outputs["LED Ring Encoder 1"].RawValueMode);
            Assert.AreEqual((byte)1, outputs["LED Ring Encoder 1"].State);
        }

        [TestMethod]
        public void Stop_ResetsStateRawValueModeAndIsActive()
        {
            var board = CreateBoardWithRingOutput(out var outputs);
            board.SetOutputDeviceValue("LED Ring Encoder 1", 43);

            board.Stop();

            Assert.AreEqual((byte)0, outputs["LED Ring Encoder 1"].State);
            Assert.IsFalse(outputs["LED Ring Encoder 1"].RawValueMode);
            Assert.IsFalse(outputs["LED Ring Encoder 1"].IsActive);
            Assert.IsNull(outputs["LED Ring Encoder 1"].LastSentMidiValue);
        }

        [TestMethod]
        public void Stop_ClearsPopulatedLastSentMidiValue()
        {
            var board = CreateBoardWithRingOutput(out var outputs);
            outputs["LED Ring Encoder 1"].LastSentMidiValue = 38;
            board.SetOutputDeviceValue("LED Ring Encoder 1", 38);

            board.Stop();

            Assert.IsNull(outputs["LED Ring Encoder 1"].LastSentMidiValue);
            Assert.IsFalse(outputs["LED Ring Encoder 1"].RawValueMode);
            Assert.IsFalse(outputs["LED Ring Encoder 1"].IsActive);
        }

        [TestMethod]
        public void SetOutputDeviceValue_FailedSendDoesNotCacheLastSentMidiValue()
        {
            var board = CreateBoardWithRingOutput(out var outputs);
            var uninitOut = (M.MidiOutputDevice)RuntimeHelpers.GetUninitializedObject(typeof(M.MidiOutputDevice));
            SetField(board, "MidiOutput", uninitOut);
            SetField(board, "IsDisconnected", false);
            SetField(board, "ActiveLayer", (string)null);

            board.SetOutputDeviceValue("LED Ring Encoder 1", 38);

            Assert.IsNull(outputs["LED Ring Encoder 1"].LastSentMidiValue);
            Assert.IsTrue((bool)typeof(MidiBoard).GetField("IsDisconnected", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(board)!);
        }

        [TestMethod]
        public void SetOutputDeviceValue_SkipsRedundantSendWhenLastSentMidiValueMatches()
        {
            var board = CreateBoardWithRingOutput(out var outputs);
            var uninitOut = (M.MidiOutputDevice)RuntimeHelpers.GetUninitializedObject(typeof(M.MidiOutputDevice));
            SetField(board, "MidiOutput", uninitOut);
            SetField(board, "IsDisconnected", false);
            SetField(board, "ActiveLayer", (string)null);

            outputs["LED Ring Encoder 1"].IsActive = true;
            outputs["LED Ring Encoder 1"].RawValueMode = true;
            outputs["LED Ring Encoder 1"].State = 38;
            outputs["LED Ring Encoder 1"].LastSentMidiValue = 38;

            // Matching cached value must NOT call UpdateOutputDeviceState / MidiOutput.Send
            board.SetOutputDeviceValue("LED Ring Encoder 1", 38);
            Assert.IsFalse((bool)typeof(MidiBoard).GetField("IsDisconnected", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(board)!);
            Assert.AreEqual((byte)38, outputs["LED Ring Encoder 1"].LastSentMidiValue);

            // Changed value MUST call UpdateOutputDeviceState -> MidiOutput.Send
            board.SetOutputDeviceValue("LED Ring Encoder 1", 39);
            Assert.IsTrue((bool)typeof(MidiBoard).GetField("IsDisconnected", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(board)!);
            Assert.IsNull(outputs["LED Ring Encoder 1"].LastSentMidiValue);
        }
    }
}
