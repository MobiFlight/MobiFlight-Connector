using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace MobiFlight.SimConnectMSFS
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct DirectSimVarValue
    {
        public double Value;
    }

    /// <summary>
    /// A variable that SimConnect can read without the WASM module.
    /// </summary>
    internal partial class DirectSimVar
    {
        private volatile bool hasValue;
        private float value;

        /// <summary>The name for SimConnect: an L-var keeps its prefix, an A-var has none.</summary>
        public string Name { get; private init; }
        public string Unit { get; private init; }

        /// <summary>The request and definition id.</summary>
        public uint Id { get; set; }

        /// <summary>The timestamp of the request.</summary>
        public long RequestedAt { get; set; }

        public bool IsFallbackLogged { get; set; }

        public bool HasValue => hasValue;

        public float Value {
            get => value;
            set {
                // The value must be visible to other threads before the flag.
                this.value = value;
                hasValue = true;
            }
        }

        // One plain read, for example "(L:NAME)", "(L:NAME:1, bool)" or "(A:NAME:1, percent)".
        // The name and the unit cannot start with a space, so a blank one does not match.
        [GeneratedRegex(@"^\s*\(\s*(?<type>[AL])\s*:\s*(?<name>\w[\w .\-]*?(?::\d+)?)\s*(?:,\s*(?<unit>[^\s,()][^,()]*?)\s*)?\)\s*$")]
        private static partial Regex PlainRead();

        /// <summary>
        /// Returns null if the WASM module must read the code.
        /// </summary>
        public static DirectSimVar Parse(string code)
        {
            var match = PlainRead().Match(code);
            if (!match.Success) return null;

            var name = match.Groups["name"].Value;
            var unit = match.Groups["unit"].Value;

            if (match.Groups["type"].Value == "L")
            {
                if (unit == "") unit = "number";
                return IsPlainLVarUnit(unit) ? new DirectSimVar { Name = $"L:{name}", Unit = unit } : null;
            }

            return IsNumericUnit(unit) ? new DirectSimVar { Name = name, Unit = unit } : null;
        }

        // SimConnect converts an L-var to other units, the WASM module keeps these rare cases.
        private static bool IsPlainLVarUnit(string unit) => unit.ToLowerInvariant() is "number" or "bool" or "enum";

        // The encoding of BCD values depends on the data type of the request.
        private static bool IsNumericUnit(string unit)
        {
            var lowerUnit = unit.ToLowerInvariant();
            var isText = lowerUnit.Contains("string");
            var isBcd = lowerUnit.Contains("bcd") || lowerUnit.Contains("bco");

            return unit != "" && !isText && !isBcd;
        }
    }
}
