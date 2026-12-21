namespace MobiFlight.BrowserMessages.Incoming
{
    /// <summary>
    /// Sent by the controller details: the input events of this controller go to the frontend.
    /// An empty serial stops it.
    /// </summary>
    public class CommandWatchController
    {
        public string Serial { get; set; }
    }
}
