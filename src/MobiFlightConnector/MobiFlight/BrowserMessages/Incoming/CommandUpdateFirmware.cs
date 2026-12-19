namespace MobiFlight.BrowserMessages.Incoming
{
    /// <summary>
    /// Updates the firmware of a single MobiFlight controller, identified by its serial
    /// </summary>
    public class CommandUpdateFirmware
    {
        public string Serial { get; set; }
    }
}
