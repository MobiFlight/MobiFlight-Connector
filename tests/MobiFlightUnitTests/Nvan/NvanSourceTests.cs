using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.InputConfig;
using MobiFlight.Nvan;
using Newtonsoft.Json;
using NVAN.A320.Sdk.Client;
using System.Collections.Generic;

namespace MobiFlight.Tests.Nvan
{
    [TestClass]
    public class NvanSourceTests
    {
        #region NvanSource

        [TestMethod]
        public void Constructor_ShouldUseNvanSourceType_WhenCreated()
        {
            // Arrange
            // Act
            var source = new NvanSource();

            // Assert
            Assert.AreEqual("NVAN", source.SourceType);
            Assert.IsNotNull(source.NvanDataRef);
            Assert.AreEqual("", source.NvanDataRef.Path);
        }

        [TestMethod]
        public void Clone_ShouldCreateEqualCopy_WhenCalled()
        {
            // Arrange
            var original = new NvanSource { NvanDataRef = new NvanDataRef { Path = "glare.fcu.altWindow" } };

            // Act
            var clone = (NvanSource)original.Clone();

            // Assert
            Assert.AreNotSame(original, clone);
            Assert.AreNotSame(original.NvanDataRef, clone.NvanDataRef);
            Assert.AreEqual(original, clone);
        }

        [TestMethod]
        public void Json_ShouldRoundTripAsSource_WhenSerialized()
        {
            // Arrange
            Source original = new NvanSource { NvanDataRef = new NvanDataRef { Path = "glare.masterWarn.capt.lit" } };

            // Act
            var json = JsonConvert.SerializeObject(original);
            var restored = JsonConvert.DeserializeObject<Source>(json);

            // Assert
            Assert.Contains("\"Type\":\"NvanSource\"", json);
            Assert.IsInstanceOfType<NvanSource>(restored);
            Assert.AreEqual(original, restored);
        }

        [TestMethod]
        public void Json_ShouldRoundTripAsInputAction_WhenSerialized()
        {
            // Arrange
            InputAction original = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };

            // Act
            var json = JsonConvert.SerializeObject(original);
            var restored = JsonConvert.DeserializeObject<InputAction>(json);

            // Assert
            Assert.IsInstanceOfType<NvanInputAction>(restored);
            Assert.AreEqual(original, restored);
        }

        [TestMethod]
        public void ContainsConfigOfSourceType_ShouldFindNvanConfigs_WhenProjectUsesNvan()
        {
            // Arrange
            var configItems = new List<IConfigItem>
            {
                new OutputConfigItem { Source = new NvanSource() }
            };

            // Act
            var containsNvan = ConfigFile.ContainsConfigOfSourceType(configItems, new NvanSource());
            var containsProSim = ConfigFile.ContainsConfigOfSourceType(configItems, new ProSimSource());

            // Assert
            Assert.IsTrue(containsNvan);
            Assert.IsFalse(containsProSim);
        }

        #endregion

        #region NvanDataRefDescription

        [TestMethod]
        public void FromDatarefInfo_ShouldMapCatalogEntry_WhenDatarefIsWritable()
        {
            // Arrange
            var info = new DatarefInfo("glare.fcu.ap1.pressed", "Glareshield / FCU", DatarefType.Bool, DatarefKind.Pushbutton, true, true, "AP 1 pushbutton");

            // Act
            var description = NvanDataRefDescription.FromDatarefInfo(info);

            // Assert
            Assert.AreEqual("glare.fcu.ap1.pressed", description.Name);
            Assert.AreEqual("Glareshield / FCU", description.Panel);
            Assert.AreEqual("bool", description.DataType);
            Assert.AreEqual("pushbutton", description.Kind);
            Assert.AreEqual("AP 1 pushbutton", description.Description);
            Assert.IsTrue(description.CanRead);
            Assert.IsTrue(description.CanWrite);
            Assert.IsTrue(description.Momentary);
            Assert.IsFalse(description.Command);
        }

        [TestMethod]
        public void FromDatarefInfo_ShouldBeWriteOnly_WhenDatarefIsCommand()
        {
            // Arrange
            var info = new DatarefInfo("perf.calc.takeoff.compute", "Performance calculators (API)", DatarefType.Int, DatarefKind.Command, false, false, "Compute");

            // Act
            var description = NvanDataRefDescription.FromDatarefInfo(info);

            // Assert
            Assert.IsFalse(description.CanRead);
            Assert.IsTrue(description.CanWrite);
            Assert.IsTrue(description.Command);
        }

        #endregion
    }
}
