using M;
using MobiFlight.Base;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight
{
    public class MidiBoardNotConnectedException : Exception
    {
        public MidiBoardNotConnectedException(string Message) : base(Message) { }
    }

    public class MidiBoardInUsageByOtherProcessException : Exception
    {
        public MidiBoardInUsageByOtherProcessException(string Message) : base(Message) { }
    }

    public class MidiBoard
    {
        public static string SerialPrefix = "MI-";
        public event ButtonEventHandler OnButtonPressed;        
        public event EventHandler OnDisconnected;

        private MidiOutputDevice MidiOutput = null;
        private MidiInputDevice MidiInput = null;                      
        private Dictionary<string, MidiBoardDevice> Inputs = new Dictionary<string, MidiBoardDevice>();
        private Dictionary<string, MidiBoardOutputDevice> Outputs = new Dictionary<string, MidiBoardOutputDevice>();
        private ConcurrentQueue<MidiMessage> MidiMessageQueue = new ConcurrentQueue<MidiMessage>();
        private Dictionary<string, InputEventArgs> LatestDeviceAnalogInputValue = new Dictionary<string, InputEventArgs>();
        private MidiBoardDefinition Definition;

        // Necessary e.g. for X-Touch Mini. Control of output LEDs depends on the active layer.
        private string ActiveLayer;
        private string name;
        private string serial;
        private bool IsDisconnected = false;

        private int EncoderNeutral = 0;
        private int EncoderRightFast;
        private int EncoderLeftFast;
        private MidiEncoderEncoding EncoderEncoding = MidiEncoderEncoding.Legacy;
        private int EncoderFastThreshold = 3;

        public static bool IsMidiBoardSerial(string serial)
        {
            return (serial != null && serial.Contains(SerialPrefix));
        }

        public virtual string Name { 
            get { return this.name; }  
        }

        public virtual string Serial
        {
            get { return SerialPrefix + this.serial; }
        }

        public bool HasMidiOutput
        {
            get { return this.MidiOutput != null; }
        }

        public MidiBoard(MidiInputDevice midiInput, MidiOutputDevice midiOutput, string name, MidiBoardDefinition def)
        {
            this.MidiInput = midiInput;
            this.MidiOutput = midiOutput;
            this.name = name;
            // Two boards of the same type get a different postfix to their name in windows
            this.serial = name.GenerateSimpleHash().ToString();
            this.Definition = def;
            if (def != null)
            {
                EncoderNeutral = def.EncoderNeutralPosition;
                EncoderEncoding = def.EncoderEncoding;
                if (def.EncoderFastThreshold.HasValue && def.EncoderFastThreshold.Value >= 1)
                    EncoderFastThreshold = def.EncoderFastThreshold.Value;
                if (!string.IsNullOrEmpty(def.InitialLayer))
                    ActiveLayer = def.InitialLayer;
            }
            EncoderRightFast = EncoderNeutral + EncoderFastThreshold;
            EncoderLeftFast = EncoderNeutral - EncoderFastThreshold;
        }

        private void SendInputEvent(InputEventArgs inputEventArgs)
        {
            OnButtonPressed?.Invoke(this, inputEventArgs);
            UpdateRelatedOutputDevices(inputEventArgs.Device.Name);
        }

        private void EnumerateDevices()
        {
            if (Definition != null && Definition.Inputs != null)
            {
                foreach (var inputDef in Definition.Inputs)
                {
                    for (int i = 0; i < inputDef.MessageIds.Count; i++)
                    {
                        string name = inputDef.GetNameWithIndex(i);
                        string label = inputDef.GetLabelWithIndex(i);

                        var inputDevice = new MidiBoardDevice() { Label = label, Name = name, Layer = inputDef.Layer };
                        if (inputDef.InputType == MidiBoardDeviceType.Button)
                            inputDevice.Type = DeviceType.Button;
                        else if (inputDef.InputType == MidiBoardDeviceType.EndlessKnob)
                            inputDevice.Type = DeviceType.Encoder;
                        else
                            inputDevice.Type = DeviceType.AnalogInput;
                        Inputs.Add(inputDevice.Name, inputDevice);
                        Log.Instance.log($"Added Input: {inputDevice.Name} Label: {inputDevice.Label} Type: {inputDevice.Type}.", LogSeverity.Debug);
                    }
                }
            }
        }

        public string MapDeviceNameToLabel(string deviceName)
        {
            if (Inputs.ContainsKey(deviceName))
                return Inputs[deviceName].Label;
            else
                return deviceName;
        }

        public void Connect()
        {
            EnumerateDevices();
            EnumerateOutputDevices();
            MidiInput.Input += MidiBoard_Input;
            try
            {
                MidiInput.Open();
                MidiInput.Start();
                MidiOutput?.Open();
            }
            catch (Exception ex)
            {
                throw new MidiBoardInUsageByOtherProcessException(ex.Message);
            }
        }

        private int ScaleAnalogValue(byte midiValue)
        {
            // Scale from 0..127 to range of 0..1023            
            return (int)Math.Round(8.0551 * midiValue);
        }        

        private void CheckAndExecuteLayerChange(string inputDeviceId)
        {
            // e.g. on X-TOUCH MINI only chance to detect layer change is via new incoming signals
            if (Inputs.ContainsKey(inputDeviceId))
            {
                var inputDevice = Inputs[inputDeviceId];
                if (ActiveLayer != inputDevice.Layer)
                {
                    // Execute layer change and update output LEDs
                    ActiveLayer = inputDevice.Layer;
                    foreach (var kvp in Outputs)
                    {
                        // Necessary because 1 button can relate to 2 different output devices.
                        // Standard LED and LED Blink. Only active output device must be updated.
                        if (kvp.Value.IsActive)
                            UpdateOutputDeviceState(kvp.Key);
                    }
                }
            }
        }

        private InputEventArgs GetDefaultInputEventArgs(MidiMessageType mType, byte channel, byte id = 0)
        {
            var inputEventArgs = new InputEventArgs();
            // Use channel+1 because all miditools show channel starting with 1, technically it starts with 0
            byte adaptedChannel = (byte)(channel + 1);

            inputEventArgs.Controller = new Base.Controller() { Name = this.Name, Serial = this.Serial };

            // TODO: semantics of Device.Type is not entirely correct but data type doesn't allow us to set it to MidiBoardDeviceType
            // We have to refactor this before merging to main.
            inputEventArgs.Device = new DeviceReference()
            {
                Name = MidiInputDefinition.GetName(mType, adaptedChannel, id),
                Label = MidiInputDefinition.GetName(mType, adaptedChannel, id),
                Type = DeviceType.Button
            };

            inputEventArgs.InputType = DeviceType.Button; // default, will be updated if found in config
            if (Inputs.ContainsKey(inputEventArgs.Device.Name))
            {
                inputEventArgs.Device.Label = Inputs[inputEventArgs.Device.Name].Label;
                inputEventArgs.Device.Type = Inputs[inputEventArgs.Device.Name].Type;
                inputEventArgs.InputType = Inputs[inputEventArgs.Device.Name].Type;
            }
            return inputEventArgs;
        }

        private void UpdateRelatedOutputDevices(string inputDeviceId)
        {
            if (Inputs.ContainsKey(inputDeviceId))
            {
                var inputDevice = Inputs[inputDeviceId];              
                foreach (var outputDevice in inputDevice.RelatedOutputDevices)
                {
                    // Necessary because 1 button can relate to 2 different output devices.
                    // Standard LED and LED Blink. Only active must be updated.
                    if (outputDevice.IsActive)
                        UpdateOutputDeviceState(outputDevice.Name);
                }
            }
        }

        private void ProcessNoteMidiMessage(byte channel, byte id, byte velocity, bool isNoteOff)
        { 
            var inputEventArgs = GetDefaultInputEventArgs(MidiMessageType.Note, channel, id);            
            CheckAndExecuteLayerChange(inputEventArgs.Device.Name); 

            // BUTTON
            if (inputEventArgs.Device.Type == DeviceType.Button)
            {
                if (isNoteOff)
                    inputEventArgs.Value = (int)MobiFlightButton.InputEvent.RELEASE;
                else
                    inputEventArgs.Value = (int)MobiFlightButton.InputEvent.PRESS;
                SendInputEvent(inputEventArgs);
            }
            // ANALOG INPUT
            else if (inputEventArgs.Device.Type == DeviceType.AnalogInput)
            {
                if (!isNoteOff)
                {
                    inputEventArgs.Value = ScaleAnalogValue(velocity);
                    LatestDeviceAnalogInputValue[inputEventArgs.Device.Name] = inputEventArgs;
                }
            }
        }

        private void ProcessPitchMidiMessage(byte channel, short pitch)
        {
            // only one available pitch per channel
            var inputEventArgs = GetDefaultInputEventArgs(MidiMessageType.Pitch, channel);
            CheckAndExecuteLayerChange(inputEventArgs.Device.Name);

            // Scale from 0..16383 to range of 0..1023   
            inputEventArgs.Value = (int)Math.Ceiling(pitch / 16.015);
            LatestDeviceAnalogInputValue[inputEventArgs.Device.Name] = inputEventArgs;          
        }

        private bool TryDecodeEncoderValue(byte value, out int inputEventValue)
        {
            if (EncoderEncoding == MidiEncoderEncoding.MackieSignMagnitude)
            {
                int magnitude = value & 0x3F;
                if (magnitude == 0)
                {
                    inputEventValue = 0;
                    return false;
                }
                int delta = (value & 0x40) != 0 ? -magnitude : magnitude;
                return TryClassifySignedDelta(delta, out inputEventValue);
            }

            if (EncoderEncoding == MidiEncoderEncoding.TwosComplement)
            {
                int delta = (value <= 63) ? value : (value - 128);
                return TryClassifySignedDelta(delta, out inputEventValue);
            }

            // Legacy encoding: preserve historical behavior
            int newValue = (Math.Abs((EncoderNeutral - value)) <= 63) ? value : (value - 128);
            if (newValue >= EncoderRightFast)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.RIGHT_FAST;
                return true;
            }
            if (newValue > EncoderNeutral)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.RIGHT;
                return true;
            }
            if (newValue <= EncoderLeftFast)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.LEFT_FAST;
                return true;
            }
            if (newValue < EncoderNeutral)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.LEFT;
                return true;
            }

            inputEventValue = 0;
            return false;
        }

        private bool TryClassifySignedDelta(int delta, out int inputEventValue)
        {
            if (delta >= EncoderFastThreshold)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.RIGHT_FAST;
                return true;
            }
            if (delta > 0)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.RIGHT;
                return true;
            }
            if (delta <= -EncoderFastThreshold)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.LEFT_FAST;
                return true;
            }
            if (delta < 0)
            {
                inputEventValue = (int)MobiFlightEncoder.InputEvent.LEFT;
                return true;
            }
            inputEventValue = 0;
            return false;
        }

        private void ProcessCCMidiMessage(byte channel, byte id, byte value)
        {
            var inputEventArgs = GetDefaultInputEventArgs(MidiMessageType.CC, channel, id);
            CheckAndExecuteLayerChange(inputEventArgs.Device.Name);

            // BUTTON
            if (inputEventArgs.InputType == DeviceType.Button)
            {
                if (value == 0)
                    inputEventArgs.Value = (int)MobiFlightButton.InputEvent.RELEASE;
                else
                    inputEventArgs.Value = (int)MobiFlightButton.InputEvent.PRESS;
                SendInputEvent(inputEventArgs);
            }
            // ANALOG INPUT
            else if (inputEventArgs.InputType == DeviceType.AnalogInput)
            {
                inputEventArgs.Value = ScaleAnalogValue(value);
                LatestDeviceAnalogInputValue[inputEventArgs.Device.Name] = inputEventArgs;
            }     
            // ENCODER
            else if (inputEventArgs.InputType == DeviceType.Encoder)
            {
                if (TryDecodeEncoderValue(value, out int encoderEvent))
                {
                    inputEventArgs.Value = encoderEvent;
                    SendInputEvent(inputEventArgs);
                }
            }            
        }

        private void SendLatestAnalogInputValues()
        {
            foreach (var kvp in LatestDeviceAnalogInputValue)
            {
                SendInputEvent(kvp.Value);
            }
            LatestDeviceAnalogInputValue.Clear();
        }

        public void ProcessMessages()
        {
            while (MidiMessageQueue.TryDequeue(out var message))
            {
                if (message is MidiMessageNoteOn)
                {
                    var m = (MidiMessageNoteOn)message;
                    ProcessNoteMidiMessage(m.Channel, m.NoteId, m.Velocity, isNoteOff: false);
                }
                else if (message is MidiMessageNoteOff)
                {
                    var m = (MidiMessageNoteOff)message;
                    ProcessNoteMidiMessage(m.Channel, m.NoteId, m.Velocity, isNoteOff: true);
                }
                else if (message is MidiMessageCC)
                {
                    var m = (MidiMessageCC)message;
                    ProcessCCMidiMessage(m.Channel, m.ControlId, m.Value);
                }
                else if (message is MidiMessageChannelPitch)
                {
                    var m = (MidiMessageChannelPitch)message;
                    ProcessPitchMidiMessage(m.Channel, m.Pitch);
                }
            }
            SendLatestAnalogInputValues();           
        }

        private void MidiBoard_Input(object sender, MidiInputEventArgs args)
        {
            MidiMessageQueue.Enqueue(args.Message);
        }

        private MidiBoardDevice FindInputDeviceByLabel(string label)
        {            
            var list = Inputs.Where(kvp => kvp.Value.Label == label);
            if (list.Count() > 0)
            {
                return list.First().Value;
            }
            else
            {
                Log.Instance.log($"Error MidiBoard could not find related input device: {label}.", LogSeverity.Error);            
                return null;
            }
        }

        private void CreateOutputDevice(MidiOutputDefinition output, int index, MidiBoardDevice relatedInput, bool isBlink)
        {
            string label = output.GetLabelWithIndex(index);
            MidiBoardOutputDevice od = new MidiBoardOutputDevice()
            {
                Label = isBlink ? $"{label} - Blink " : label,
                Name = isBlink ? $"{label} - Blink " : label,
                Layer = output.Layer,
                MessageType = output.MessageType,
                Channel = output.MessageChannel,
                Id = output.MessageIds[index],
                ValueOn = isBlink ? output.ValueBlinkOn.Value : output.ValueOn,
                ValueOff = output.ValueOff
            };
            Outputs.Add(od.Name, od);
            Log.Instance.log($"Added Output: {od.Name} Label: {od.Label} Type: {od.Type}.", LogSeverity.Debug);
            Log.Instance.log($"Channel: {od.Channel} Id: {od.Id} ValueOn: {od.ValueOn} ValueOff: {od.ValueOff}.", LogSeverity.Debug);
            relatedInput?.RelatedOutputDevices.Add(od); // create reference to update on input change     
        }

        private void EnumerateOutputDevices()
        {
            Outputs.Clear();
            if (Definition != null && Definition.Outputs != null)
            {
                foreach (var outputDef in Definition.Outputs)
                {                    
                    for (int i = 0; i < outputDef.MessageIds.Count; i++)
                    {
                        // Get related input if configured
                        MidiBoardDevice relatedInput = null;
                        if (!string.IsNullOrEmpty(outputDef.RelatedInputLabel))
                        {
                            string relatedLabel = outputDef.RelatedInputLabel.Replace("%", outputDef.RelatedIds[i]);                        
                            relatedInput = FindInputDeviceByLabel(relatedLabel);
                        }

                        // Add regular LED output device
                        CreateOutputDevice(outputDef, i, relatedInput, isBlink: false);

                        // Add additional LED blink device, if blink value configured 
                        if (outputDef.ValueBlinkOn != null)
                        {
                            CreateOutputDevice(outputDef, i, relatedInput, isBlink: true);
                        }
                    }
                }
            }
        }

        public List<MidiBoardDevice> GetAvailableDevices()
        {
            return Inputs.Values.ToList();
        }

        public List<MidiBoardOutputDevice> GetAvailableOutputDevices()
        {
            return Outputs.Values.ToList();
        }

        public virtual void SetOutputDeviceState(string name, byte state)
        {            
            if (Outputs.ContainsKey(name))
            {
                Outputs[name].IsActive= true;
                if (Outputs[name].State != state)
                {
                    Outputs[name].State = state;
                    UpdateOutputDeviceState(name);
                }
            }
        }

        private void UpdateOutputDeviceState(string name)
        {
            Log.Instance.log($"UpdateOutputDeviceState Name: {name}, HasMidiOutput: {HasMidiOutput}, IsDisconnected: {IsDisconnected}.", LogSeverity.Debug);
            if (HasMidiOutput && !IsDisconnected)
            {                
                var dev = Outputs[name];
                // Only update if part of active layer
                if (ActiveLayer == dev.Layer)
                {
                    byte outputValue = dev.State == 0 ? dev.ValueOff : dev.ValueOn;
                    Log.Instance.log($"Updating Output: {name} with State: {dev.State} and Value: {outputValue}.", LogSeverity.Debug);
                    byte adaptedChannel = (byte)(dev.Channel - 1);
                    try
                    {
                        if (dev.MessageType == MidiMessageType.CC)
                            MidiOutput.Send(new MidiMessageCC(dev.Id, outputValue, adaptedChannel));
                        else if (dev.MessageType == MidiMessageType.Note)
                            MidiOutput.Send(new MidiMessageNoteOn(dev.Id, outputValue, adaptedChannel));
                    }
                    catch (Exception ex)
                    {
                        // Midiboard disconnected
                        IsDisconnected = true;
                        OnDisconnected?.Invoke(this, null);
                    }
                }                                              
            }      
        }

        public void Stop()
        {
            foreach (var kvp in Outputs)
            {
                kvp.Value.State = 0;
                if (kvp.Value.IsActive)
                    UpdateOutputDeviceState(kvp.Key);
                kvp.Value.IsActive = false;                
            }
        }

        public void Shutdown()
        {
            try
            {
                if (this.MidiOutput.IsOpen)
                {
                    MidiOutput.Close();
                }
                if (this.MidiInput.IsOpen)
                {
                    MidiInput.Input -= MidiBoard_Input;
                    MidiInput.Close();
                }
            }
            catch (Exception)
            {
                // Do nothing. Exception when MidiBoard already was disconnected from PC.
            }
        }
    }
}