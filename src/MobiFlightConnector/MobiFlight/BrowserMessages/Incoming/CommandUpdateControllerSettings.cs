namespace MobiFlight.BrowserMessages.Incoming
{
    /// <summary>
    /// Changes the settings of a single controller, identified by its serial
    /// </summary>
    public class CommandUpdateControllerSettings
    {
        public string Serial { get; set; }
        public bool Enabled { get; set; }
        public string DefinitionId { get; set; }
    }
}
