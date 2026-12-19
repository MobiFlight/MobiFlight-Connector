namespace MobiFlight.BrowserMessages.Incoming
{
    /// <summary>
    /// Removes a controller from the list of known controllers, identified by its serial
    /// </summary>
    public class CommandRemoveController
    {
        public string Serial { get; set; }
    }
}
