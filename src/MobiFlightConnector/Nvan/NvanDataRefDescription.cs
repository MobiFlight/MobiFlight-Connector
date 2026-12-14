using NVAN.A320.Sdk.Client;

namespace MobiFlight.Nvan
{
    /// <summary>
    /// One entry of the NVAN dataref catalog, as sent to the frontend.
    /// </summary>
    public class NvanDataRefDescription
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Panel { get; set; }
        /// <summary>bool, int, float or string</summary>
        public string DataType { get; set; }
        /// <summary>pushbutton, switch, rotary, encoder, analog, light, service, failure, output, gate or command</summary>
        public string Kind { get; set; }
        public bool CanRead { get; set; } = true;
        public bool CanWrite { get; set; }
        public bool Momentary { get; set; }
        public bool Command { get; set; }

        public static NvanDataRefDescription FromDatarefInfo(DatarefInfo info)
        {
            return new NvanDataRefDescription
            {
                Name = info.Path,
                Description = info.Description,
                Panel = info.Panel,
                DataType = info.Type.ToString().ToLowerInvariant(),
                Kind = info.Kind.ToString().ToLowerInvariant(),
                // command datarefs have no value to show
                CanRead = !info.Command,
                CanWrite = info.Writable || info.Command,
                Momentary = info.Momentary,
                Command = info.Command
            };
        }
    }
}
