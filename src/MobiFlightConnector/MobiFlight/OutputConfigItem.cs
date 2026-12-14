using MobiFlight.Base;
using MobiFlight.InputConfig;
using MobiFlight.Modifier;
using MobiFlight.OutputConfig;
using Newtonsoft.Json;
using System;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace MobiFlight
{
    public class OutputConfigItem : ConfigItem, IXmlSerializable, ICloneable, Firmware.IConfigRefConfigItem
    {
        // we initialize a cultureInfo object 
        // which is used for serialization
        // independently from current cultureInfo
        // @see: https://forge.simple-solutions.de/issues/275
        [JsonIgnore]
        public System.Globalization.CultureInfo serializationCulture = new System.Globalization.CultureInfo("de");

        public Source Source { get; set; }
        public ConnectorValue       TestValue                   { get; set; }

        public override IDeviceConfig Device { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public InputConfig.ButtonInputConfig ButtonInputConfig { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public InputConfig.AnalogInputConfig AnalogInputConfig { get; set; }

        [JsonIgnore]
        public bool HasInputAction => Controller == null && (ButtonInputConfig != null || AnalogInputConfig != null);

        public OutputConfigItem()
        {
            Source = null;
            TestValue = new ConnectorValue() { type = FSUIPCOffsetType.Float, Float64 = 1 };
            Modifiers = new ModifierList();
            Device = null;
            Preconditions = new PreconditionList();
            ConfigRefs = new ConfigRefList();
            ButtonInputConfig = null;
            AnalogInputConfig = null;
        }

        public override bool Equals(object obj)
        {
            if (obj == null || !(obj is OutputConfigItem item)) return false;
            if (!base.Equals(obj)) return false;

            return (
                (Source?.AreEqual(item.Source) ?? item.Source == null) &&
                TestValue.AreEqual(item.TestValue) &&
                Device.AreEqual(item.Device) &&
                ButtonInputConfig.AreEqual(item.ButtonInputConfig) &&
                AnalogInputConfig.AreEqual(item.AnalogInputConfig)
            );
        }

        public System.Xml.Schema.XmlSchema GetSchema()
        {
            return (null);
        }

        public virtual void ReadXml(XmlReader reader)
        {
            if (reader.ReadToDescendant("source"))
            {
                // try to read it as FSUIPC Offset
                if (reader["type"] == "SimConnect")
                {
                    Source = new SimConnectSource();
                    (Source as SimConnectSource).SimConnectValue.ReadXml(reader);
                }
                else if (reader["type"] == "Variable")
                {
                    Source = new VariableSource();
                    (Source as VariableSource).MobiFlightVariable.ReadXml(reader);
                }
                else if (reader["type"] == "XplaneDataRef")
                {
                    Source = new XplaneSource();
                    (Source as XplaneSource).XplaneDataRef.ReadXml(reader);
                }
                else if (reader["type"] == "ProSimDataRef")
                {
                    Source = new ProSimSource();
                    (Source as ProSimSource).ProSimDataRef.ReadXml(reader);
                }
                else if (reader["type"] == "NvanDataRef")
                {
                    Source = new NvanSource();
                    (Source as NvanSource).NvanDataRef.ReadXml(reader);
                }
                else
                {
                    Source = new FsuipcSource();
                    (Source as FsuipcSource).FSUIPC.ReadXml(reader);

                    if ((Source as FsuipcSource).FSUIPC.OffsetType == FSUIPCOffsetType.String)
                    {
                        // this is a special case for backward compatibility
                        // https://github.com/MobiFlight/MobiFlight-Connector/issues/1348
                        Modifiers = new FsuipcStringModifierList();
                    }
                }

                // backward compatibility
                if (reader["multiplier"] != null)
                {
                    double multiplier = Double.Parse(reader["multiplier"], serializationCulture);
                    if (multiplier != 1.0)
                    {
                        Modifiers.Transformation.Active = true;
                        // we have to replace the decimal in case "," is used (german style)
                        Modifiers.Transformation.Expression = "$*" + multiplier.ToString().Replace(',', '.');
                    }
                }
                reader.Read();
            }

            if (reader.LocalName == "test")
            {
                if (reader["type"] != null)
                {
                    if (reader["type"] == FSUIPCOffsetType.String.ToString())
                    {
                        TestValue.type = FSUIPCOffsetType.String;
                        TestValue.String = reader["value"];
                    }
                    else
                    {
                        if (!Double.TryParse(reader["value"], out TestValue.Float64))
                        {
                            Log.Instance.log("Error reading config.", LogSeverity.Error);
                        }
                    }
                }
                reader.Read();
            }

            if (reader.LocalName == "modifiers")
            {
                Modifiers.ReadXml(reader);
            }
            else if (reader.LocalName == "comparison")
            {
                // backward compatibility when we have comparison
                // as a single node instead of modifiers
                Modifiers.Comparison.ReadXml(reader);
                reader.Read();
            }

            if (reader.LocalName == "display")
            {
                var DeviceType = reader["type"];

                // preserve backward compatibility
                if (DeviceType == "Pin") DeviceType = MobiFlightOutput.TYPE;
                if (DeviceType == ArcazeLedDigit.OLDTYPE) DeviceType = ArcazeLedDigit.TYPE;

                Controller = SerialNumber.CreateController(reader["serial"]);

                // TODO: MobiFlight*.TYPE belong to the runtime classes; the OutputConfig.* classes should own their type names.
                if (DeviceType == MobiFlightOutput.TYPE)
                {
                    Device = new OutputConfig.Output();
                    (Device as OutputConfig.Output).ReadXml(reader);
                }
                else if (DeviceType == MobiFlightLedModule.TYPE)
                {
                    Device = new OutputConfig.LedModule();
                    (Device as OutputConfig.LedModule).XmlRead(reader);
                }
                else if (DeviceType == MobiFlightServo.TYPE)
                {
                    Device = new OutputConfig.Servo();
                    (Device as Servo).ReadXml(reader);
                }
                else if (DeviceType == MobiFlightStepper.TYPE)
                {
                    Device = new OutputConfig.Stepper();
                    (Device as Stepper).ReadXml(reader);
                }
                else if (DeviceType == OutputConfig.LcdDisplay.DeprecatedType)
                {
                    Device = new OutputConfig.LcdDisplay();
                    (Device as LcdDisplay).ReadXml(reader);
                }
                else if (DeviceType == MobiFlightShiftRegister.TYPE)
                {
                    Device = new OutputConfig.ShiftRegister();
                    (Device as ShiftRegister).ReadXml(reader);
                }
                else if (DeviceType == MobiFlightCustomDevice.TYPE)
                {
                    Device = new OutputConfig.CustomDevice();
                    (Device as CustomDevice).ReadXml(reader);
                }
                else if (DeviceType == "InputAction")
                {
                    // Issue 3682: older versions kept the serial of the previous output device
                    Controller = null;
                    reader.Read();

                    if (reader.Name == "button")
                    {
                        ButtonInputConfig = new ButtonInputConfig();
                        ButtonInputConfig.ReadXml(reader);
                    }
                    else if (reader.Name == "analog")
                    {
                        AnalogInputConfig = new AnalogInputConfig();
                        AnalogInputConfig.ReadXml(reader);
                    }

                    // read to the end of the InputAction
                    reader.Read();
                }

                // Actually interpolation is in he wrong spot. :(
                // it should not be nested
                // it should be outside of the display node
                if (reader.LocalName == "interpolation")
                {
                    var interpolation = new Interpolation();
                    interpolation.ReadXml(reader);
                    Modifiers.Items.Add(interpolation);

                    if (reader.LocalName == "interpolation")
                        reader.Read();

                    if (reader.LocalName == "display")
                        reader.ReadEndElement(); // this closes the display node
                }

                if (reader.LocalName == "display" && reader.NodeType == XmlNodeType.Element)
                    reader.Read();

                // forward
                if (reader.LocalName == "display" && reader.NodeType == XmlNodeType.EndElement)
                    reader.ReadEndElement();
            }

            // Actually interpolation is in he wrong spot. :(
            // it should not be nested
            // it should be outside of the display node
            if (reader.LocalName == "interpolation")
            {
                var interpolation = new Interpolation();
                interpolation.ReadXml(reader);
                Modifiers.Items.Add(interpolation);

                if (reader.LocalName == "interpolation")
                    reader.Read();

                if (reader.LocalName == "display" && reader.NodeType == XmlNodeType.EndElement)
                    reader.Read(); // this closes the display node
            }

            // read precondition settings if present
            if (reader.LocalName == "precondition" || reader.LocalName == "preconditions")
            {
                Preconditions.ReadXml(reader);
            }

            if (reader.LocalName == "transformation")
            {
                // Transform.ReadXml(reader);
                var transform = new Transformation();
                transform.ReadXml(reader);
                Modifiers.Items.Insert(0, transform);
                reader.Read();
            }

            if (reader.LocalName == "configrefs")
            {
                bool atPosition = false;
                // read precondition settings if present
                if (reader.ReadToDescendant("configref"))
                {
                    // load a list
                    do
                    {
                        ConfigRef tmp = new ConfigRef();
                        tmp.ReadXml(reader);
                        ConfigRefs.Add(tmp);
                    } while (reader.LocalName == "configref");
                }
            }

            // read to the end of preconditions-node
            if ((reader.LocalName == "configrefs" || reader.LocalName == "settings" || reader.LocalName == "config") && reader.NodeType == XmlNodeType.EndElement)
                reader.ReadEndElement();
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteStartElement("source");
                if (Source is FsuipcSource)
                    (this.Source as FsuipcSource).FSUIPC.WriteXml(writer);
                else if (Source is VariableSource)
                    (this.Source as VariableSource).MobiFlightVariable.WriteXml(writer);
                else if (Source is XplaneSource)
                    (this.Source as XplaneSource).XplaneDataRef.WriteXml(writer);
                else if (Source is SimConnectSource)
                    (this.Source as SimConnectSource).SimConnectValue.WriteXml(writer);
                else if (Source is ProSimSource)
                    (this.Source as ProSimSource).ProSimDataRef.WriteXml(writer);
                else if (Source is NvanSource)
                    (this.Source as NvanSource).NvanDataRef.WriteXml(writer);
            writer.WriteEndElement();

            writer.WriteStartElement("test");
                writer.WriteAttributeString("type", TestValue.type.ToString());
                writer.WriteAttributeString("value", TestValue.ToString());
            writer.WriteEndElement();

            Modifiers.WriteXml(writer);

            var DeviceType = HasInputAction ? "InputAction" : Device?.Type;

            // TODO: The legacy XML name "Display Module" differs from Device.Type "LedModule".
            // The type naming needs a controller-independent cleanup; see the config dialog rewrite.
            // Xml file saving is disabled but unit tests are still using this code path.
            if (DeviceType == "LedModule") DeviceType = MobiFlightLedModule.TYPE;

            writer.WriteStartElement("display");
                writer.WriteAttributeString("type", DeviceType);
                writer.WriteAttributeString("serial", SerialNumber.BuildFullSerial(Controller) ?? SerialNumber.NOT_SET);

            if (Device is LedModule)
            {
                (Device as LedModule).WriteXml(writer);
            }
            else if (DeviceType == MobiFlightServo.TYPE)
            {
                (Device as Servo).WriteXml(writer);
            }
            else if (DeviceType == MobiFlightStepper.TYPE)
            {
                (Device as Stepper).WriteXml(writer);
            }
            else if (DeviceType == MobiFlightLcdDisplay.TYPE)
            {
                (Device as LcdDisplay).WriteXml(writer);
            }
            else if (DeviceType == MobiFlightShiftRegister.TYPE)
            {
                (Device as ShiftRegister).WriteXml(writer);
            }
            else if (DeviceType == MobiFlightCustomDevice.TYPE)
            {
                (Device as CustomDevice).WriteXml(writer);
            }
            else if (DeviceType == "InputAction")
            {
                if (ButtonInputConfig != null)
                {
                    writer.WriteStartElement("button");
                    ButtonInputConfig.WriteXml(writer);
                    writer.WriteEndElement();
                }
                else if (AnalogInputConfig != null)
                {
                    writer.WriteStartElement("analog");
                    AnalogInputConfig.WriteXml(writer);
                    writer.WriteEndElement();
                }
            }
            else if (DeviceType == MobiFlightOutput.TYPE)
            {
                (Device as Output).WriteXml(writer);
            }
                                
            writer.WriteEndElement(); // end of display

            Preconditions.WriteXml(writer);

            writer.WriteStartElement("configrefs");
            foreach (ConfigRef p in ConfigRefs)
            {
                p.WriteXml(writer);
            }
            writer.WriteEndElement();
        }

        public OutputConfigItem(OutputConfigItem config) : base(config)
        {
            this.Source = config.Source?.Clone() as Source;
            
            this.Controller = config.Controller?.Clone() as Controller;

            this.Device = config.Device?.Clone() as IDeviceConfig;

            this.Preconditions = Preconditions.Clone() as PreconditionList;

            this.ConfigRefs = config.ConfigRefs.Clone() as ConfigRefList;
            this.ButtonInputConfig = config.ButtonInputConfig?.Clone() as InputConfig.ButtonInputConfig;
            this.AnalogInputConfig = config.AnalogInputConfig?.Clone() as InputConfig.AnalogInputConfig;

            this.Modifiers = config.Modifiers.Clone() as ModifierList;
            this.TestValue = config.TestValue.Clone() as ConnectorValue;
        }

        public override object Clone()
        {
            OutputConfigItem clone = new OutputConfigItem(this);
            return clone;
        }

        public override Base.IConfigItem Duplicate()
        {
            return new OutputConfigItem(this) { GUID = System.Guid.NewGuid().ToString() };
        }

        protected override IDeviceConfig GetDeviceConfig() => Device;
    }
}