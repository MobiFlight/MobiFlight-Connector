using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MobiFlight.Tests
{
    [TestClass]
    public class MidiBoardNoteVelocityTests
    {
        private static void SetField(object target, string name, object value)
        {
            typeof(MidiBoard).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);
        }

        private static MidiBoard CreateTestBoard(out List<InputEventArgs> events)
        {
            var captured = new List<InputEventArgs>();
            var def = new MidiBoardDefinition
            {
                InstanceName = "TestBoard",
                EncoderNeutralPosition = 0,
                Inputs = new List<MidiInputDefinition>
                {
                    new MidiInputDefinition
                    {
                        Label = "Button %",
                        LabelIds = new[] { "1" },
                        InputType = MidiBoardDeviceType.Button,
                        MessageType = MidiMessageType.Note,
                        MessageChannel = 1,
                        MessageIds = new List<byte> { 40 }
                    },
                    new MidiInputDefinition
                    {
                        Label = "Pad %",
                        LabelIds = new[] { "1" },
                        InputType = MidiBoardDeviceType.Fader,
                        MessageType = MidiMessageType.Note,
                        MessageChannel = 1,
                        MessageIds = new List<byte> { 41 }
                    }
                }
            };
            var board = (MidiBoard)RuntimeHelpers.GetUninitializedObject(typeof(MidiBoard));
            SetField(board, "Inputs", new Dictionary<string, MidiBoardDevice>());
            SetField(board, "Outputs", new Dictionary<string, MidiBoardOutputDevice>());
            SetField(board, "LatestDeviceAnalogInputValue", new Dictionary<string, InputEventArgs>());
            SetField(board, "Definition", def);
            SetField(board, "name", "TestBoard");
            SetField(board, "serial", "TestSerial");
            SetField(board, "EncoderNeutral", 0);
            typeof(MidiBoard).GetMethod("EnumerateDevices", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(board, null);
            board.OnButtonPressed += (s, e) => captured.Add(e);
            events = captured;
            return board;
        }

        [TestMethod]
        public void NoteOn_ZeroVelocity_TriggersButtonRelease()
        {
            var board = CreateTestBoard(out var events);
            var proc = typeof(MidiBoard).GetMethod("ProcessNoteMidiMessage", BindingFlags.NonPublic | BindingFlags.Instance)!;

            // Press: NoteOn vel=127 -> PRESS (channel 0 == MIDI channel 1)
            proc.Invoke(board, new object[] { (byte)0, (byte)40, (byte)127, false });
            // Release (MC Mode): NoteOn vel=0 -> RELEASE
            proc.Invoke(board, new object[] { (byte)0, (byte)40, (byte)0, false });
            // Release (Standard Mode): NoteOff -> RELEASE
            proc.Invoke(board, new object[] { (byte)0, (byte)40, (byte)0, true });

            Assert.AreEqual(3, events.Count);
            Assert.AreEqual((int)MobiFlightButton.InputEvent.PRESS, events[0].Value);
            Assert.AreEqual((int)MobiFlightButton.InputEvent.RELEASE, events[1].Value);
            Assert.AreEqual((int)MobiFlightButton.InputEvent.RELEASE, events[2].Value);
        }

        [TestMethod]
        public void NoteOn_ZeroVelocity_DoesNotBreakAnalogInput()
        {
            var board = CreateTestBoard(out _);
            var proc = typeof(MidiBoard).GetMethod("ProcessNoteMidiMessage", BindingFlags.NonPublic | BindingFlags.Instance)!;

            proc.Invoke(board, new object[] { (byte)0, (byte)41, (byte)0, false });

            var latest = (Dictionary<string, InputEventArgs>)typeof(MidiBoard)
                .GetField("LatestDeviceAnalogInputValue", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(board)!;

            Assert.IsTrue(latest.ContainsKey("Note 1_41"));
            Assert.AreEqual(0, latest["Note 1_41"].Value);
        }
    }
}
