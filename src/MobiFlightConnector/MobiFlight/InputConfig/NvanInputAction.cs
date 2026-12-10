using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace MobiFlight.InputConfig
{
    /// <summary>
    /// Writes a value to an NVAN A320 Professional dataref.
    /// Momentary pushbuttons (e.g. glare.fcu.ap1.pressed) need 1 on press and 0 on release.
    /// </summary>
    public class NvanInputAction : InputAction, ICloneable
    {
        new public const string Label = "NVAN";
        public const string TYPE = "NvanInputAction";

        public string Path { get; set; } = "";
        public string Expression { get; set; } = "$";

        public override object Clone()
        {
            return new NvanInputAction
            {
                Path = Path,
                Expression = Expression
            };
        }

        public override void ReadXml(XmlReader reader)
        {
            Path = reader.GetAttribute("path") ?? "";
            Expression = reader.GetAttribute("expression") ?? "$";
        }

        public override void WriteXml(XmlWriter writer)
        {
            writer.WriteAttributeString("type", TYPE);
            writer.WriteAttributeString("path", Path);
            writer.WriteAttributeString("expression", Expression);
        }

        public override void execute(
            CacheCollection cacheCollection,
            InputEventArgs args,
            List<ConfigRefValue> configRefs)
        {
            var nvanCache = cacheCollection?.nvanCache;
            if (string.IsNullOrEmpty(Path) || nvanCache == null || !nvanCache.IsConnected())
                return;

            try
            {
                var expression = Expression ?? "";
                var replacements = new List<Tuple<string, string>>();

                if (expression.Contains("@"))
                {
                    replacements.Add(new Tuple<string, string>("@", args?.Value.ToString(CultureInfo.InvariantCulture) ?? "0"));
                }

                if (expression.Contains("$"))
                {
                    // Encoders are click counters: writing "$+1" computed from an unknown value would jump the knob
                    if (!nvanCache.TryReadDataref(Path, out var currentValue))
                    {
                        Log.Instance.log($"NVAN Input Action skipped: waiting for the current value of {Path}", LogSeverity.Debug);
                        return;
                    }
                    replacements.Add(new Tuple<string, string>("$", Convert.ToString(currentValue, CultureInfo.InvariantCulture) ?? "0"));
                }

                if (configRefs != null)
                {
                    foreach (var item in configRefs)
                    {
                        if (item.ConfigRef != null && !string.IsNullOrEmpty(item.ConfigRef.Placeholder))
                        {
                            replacements.Add(new Tuple<string, string>(item.ConfigRef.Placeholder, item.Value));
                        }
                    }
                }

                var value = Replace(expression, replacements);
                var convertedValue = ConvertValue(value);

                nvanCache.writeDataref(Path, convertedValue);
                Log.Instance.log($"NVAN Input Action executed: Writing {convertedValue} to {Path}", LogSeverity.Debug);
            }
            catch (Exception ex)
            {
                Log.Instance.log($"NVAN Input Action failed: {ex.Message}", LogSeverity.Error);
            }
        }

        /// <summary>
        /// Converts the evaluated expression to a number or bool where possible, otherwise keeps the text.
        /// </summary>
        public static object ConvertValue(string value)
        {
            if (value == null) return "";

            // NCalc formats its result with the current culture (e.g. "1,5" in German)
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number) ||
                double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                return number;
            }

            if (bool.TryParse(value, out var boolValue))
            {
                return boolValue;
            }

            return value;
        }

        public override bool Equals(object obj)
        {
            return obj is NvanInputAction other &&
                   Path == other.Path &&
                   Expression == other.Expression;
        }

        public override int GetHashCode()
        {
            return (Path?.GetHashCode() ?? 0) ^ (Expression?.GetHashCode() ?? 0);
        }
    }
}
