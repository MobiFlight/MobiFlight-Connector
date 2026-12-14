using System.Collections.Generic;
using System.Threading.Tasks;

namespace MobiFlight.Nvan
{
    /// <summary>
    /// Connection to NVAN A320 Professional Systems over its WebSocket dataref API.
    /// </summary>
    public interface NvanCacheInterface : Base.CacheInterface
    {
        /// <summary>
        /// Returns the last value of a dataref: a string for string datarefs, a double otherwise.
        /// The first read of a path subscribes to it and returns 0 until Systems sends its value.
        /// </summary>
        object readDataref(string datarefPath);

        /// <summary>
        /// Like <see cref="readDataref"/>, but false while the value is not known yet (first read, or
        /// waiting for Systems), so a relative write such as an encoder's "$+1" is not computed from 0.
        /// </summary>
        bool TryReadDataref(string datarefPath, out object value);

        /// <summary>
        /// Subscribes to datarefs before they are first used, so relative writes ("1-$", "$+1")
        /// already know the current value on the first press. Paths already subscribed are skipped.
        /// </summary>
        void Prefetch(IEnumerable<string> datarefPaths);

        /// <summary>
        /// Writes a dataref. Numbers and bools are sent as numbers, strings are sent as text to string datarefs.
        /// </summary>
        void writeDataref(string datarefPath, object value);

        Dictionary<string, NvanDataRefDescription> GetDataRefDescriptions();

        /// <summary>
        /// Reads the dataref catalog from Systems.
        /// </summary>
        /// <returns>true if the catalog was read</returns>
        Task<bool> RefreshDataDefinitionsAsync();
    }
}
