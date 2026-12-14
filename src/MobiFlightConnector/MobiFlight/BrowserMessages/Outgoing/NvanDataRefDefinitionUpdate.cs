using MobiFlight.Nvan;
using System.Collections.Generic;

namespace MobiFlight.BrowserMessages.Outgoing
{
    public class NvanDataRefDefinitionUpdate
    {
        public Dictionary<string, NvanDataRefDescription> DataRefs { get; set; } = new Dictionary<string, NvanDataRefDescription>();
    }
}
