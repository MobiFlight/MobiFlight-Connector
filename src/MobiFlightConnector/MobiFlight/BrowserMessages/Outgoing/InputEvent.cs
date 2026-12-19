namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// An input event of the controller that the controller details watch.
    /// </summary>
    public class InputEvent
    {
        public string Serial { get; set; }

        /// <summary>The device name, e.g. "Button 1" or "Lights:3" for a pin of an input shift register.</summary>
        public string DeviceName { get; set; }

        public DeviceType InputType { get; set; }

        /// <summary>The event of a button or encoder, e.g. PRESS or LEFT_FAST.</summary>
        public string Event { get; set; }

        /// <summary>The raw value; the position of an analog input or axis.</summary>
        public double Value { get; set; }
    }
}
