using MobiFlight.Base.Serialization.Json.Annotations;
using MobiFlight.Firmware;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.Base
{
    /// <summary>
    /// Represents a generic controller device
    /// </summary>
    public class Controller
    {
        /// <summary>
        /// Gets or sets the name of the controller
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the serial number associated with the object.
        /// </summary>
        public string Serial { get; set; }

        /// <summary>
        /// Gets the available devices of this controller
        /// </summary>
        public List<DeviceReference> Devices { get; set; } = new List<DeviceReference>();

        /// <summary>
        /// Whether the controller is currently detected. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ConnectionStatus? ConnectionStatus { get; set; }

        /// <summary>
        /// Whether the user enabled the controller. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? Enabled { get; set; }

        /// <summary>
        /// False for a controller the user can't disable, e.g. a board in bootloader mode, which shows up as a USB drive.
        /// Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? CanBeDisabled { get; set; }

        /// <summary>
        /// The serial port of a compatible board without MobiFlight firmware. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Port { get; set; }

        /// <summary>
        /// The firmware of a MobiFlight controller. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ControllerFirmware Firmware { get; set; }

        /// <summary>
        /// The firmware job that runs or failed on this controller. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public FirmwareJob FirmwareJob { get; set; }

        /// <summary>
        /// The firmware MobiFlight can install on a compatible board. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<FirmwareOption> FirmwareOptions { get; set; }

        /// <summary>
        /// The devices of a MobiFlight controller as its firmware stores them, with their pins.
        /// Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Firmware.Config DeviceConfiguration { get; set; }

        /// <summary>
        /// The pins of a MobiFlight controller, from its board definition. Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<MobiFlightPin> Pins { get; set; }

        /// <summary>
        /// How many devices of each type a MobiFlight controller supports, from its board definition.
        /// Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ModuleLimits ModuleLimits { get; set; }

        /// <summary>
        /// The custom devices the firmware of a MobiFlight controller supports, null if there are none.
        /// Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<CustomDevices.CustomDevice> CustomDeviceDefinitions { get; set; }

        /// <summary>
        /// The USB vendor id as hex, e.g. "2341". Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string VendorId { get; set; }

        /// <summary>
        /// The USB product id as hex, e.g. "0042". Only set for the controller list, never persisted.
        /// </summary>
        [JsonIgnoreWhenPersistedToFile]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ProductId { get; set; }

        public Controller() {}

        public Controller(Controller other)
        {
            if (other == null) return;

            Name = other.Name;
            Serial = other.Serial;
            Devices = other.Devices.ToList();
        }

        public object Clone()
        {
            return new Controller(this); 
        }

        public override bool Equals(object obj)
        {
            if (obj == null || GetType() != obj.GetType())
                return false;

            var other = obj as Controller;

            return Name.AreEqual(other.Name) && Serial.AreEqual(other.Serial) && Devices.SequenceEqual(other.Devices);
        }

        public override int GetHashCode()
        {
            unchecked // Overflow is fine, just wrap
            {
                int hash = 17;
                // Use null-safe hash code calculation
                hash = hash * 23 + (Name?.GetHashCode() ?? 0);
                hash = hash * 23 + (Serial?.GetHashCode() ?? 0);
                hash = hash * 23 + (Devices != null ? Devices.Aggregate(0, (acc, device) => acc ^ device.GetHashCode()) : 0);
                return hash;
            }
        }

        public override string ToString()
        {
            return $"{Serial}:{Name}";
        }

        /// <summary>
        /// Determines whether the <see cref="Devices"/> property should be serialized.
        /// </summary>
        /// <returns><see langword="true"/> if <see cref="Devices"/> contains one or more elements;
        /// otherwise, <see langword="false"/>.</returns>
        public bool ShouldSerializeDevices()
        {
            return Devices != null && Devices.Count > 0;
        }
    }
}