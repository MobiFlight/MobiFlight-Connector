namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>Tells the frontend that a merge is complete.</summary>
    internal class ProfilesMerged
    {
        /// <summary>The index of the first merged profile.</summary>
        public int FirstIndex { get; set; }
    }
}
