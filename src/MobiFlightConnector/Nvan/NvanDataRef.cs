using System.Xml;

namespace MobiFlight.Nvan
{
    public class NvanDataRef
    {
        public string Path { get; set; } = "";

        public object Clone()
        {
            return new NvanDataRef { Path = Path };
        }

        public void ReadXml(XmlReader reader)
        {
            Path = reader["dataRefName"] ?? "";
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteAttributeString("type", "NvanDataRef");
            writer.WriteAttributeString("dataRefName", Path);
        }

        public override bool Equals(object obj)
        {
            return obj is NvanDataRef other && Path == other.Path;
        }

        public override int GetHashCode()
        {
            return Path?.GetHashCode() ?? 0;
        }
    }
}
