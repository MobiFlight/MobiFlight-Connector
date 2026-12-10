using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.InputConfig;
using MobiFlight.Nvan;
using Moq;
using System.IO;
using System.Text;
using System.Xml;

namespace MobiFlight.Tests.Nvan
{
    [TestClass]
    public class NvanInputActionTests
    {
        #region Construction and cloning

        [TestMethod]
        public void Constructor_ShouldUseDefaults_WhenCreated()
        {
            // Arrange
            // Act
            var action = new NvanInputAction();

            // Assert
            Assert.AreEqual("", action.Path);
            Assert.AreEqual("$", action.Expression);
        }

        [TestMethod]
        public void Clone_ShouldCopyAllProperties_WhenCalled()
        {
            // Arrange
            var original = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };

            // Act
            var clone = (NvanInputAction)original.Clone();

            // Assert
            Assert.AreNotSame(original, clone);
            Assert.AreEqual(original, clone);
        }

        [TestMethod]
        public void Equals_ShouldReturnFalse_WhenPathDiffers()
        {
            // Arrange
            var a = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };
            var b = new NvanInputAction { Path = "glare.fcu.ap2.pressed", Expression = "1" };

            // Act
            var areEqual = a.Equals(b);

            // Assert
            Assert.IsFalse(areEqual);
        }

        #endregion

        #region Xml serialization

        [TestMethod]
        public void WriteXml_ReadXml_ShouldRoundTrip_WhenActionIsSerialized()
        {
            // Arrange
            var original = new NvanInputAction { Path = "overhead.elec.bat1.pressed", Expression = "$ == 1 ? 0 : 1" };
            var sb = new StringBuilder();
            using (var writer = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                writer.WriteStartElement("onPress");
                original.WriteXml(writer);
                writer.WriteEndElement();
            }

            // Act
            var reader = XmlReader.Create(new StringReader(sb.ToString()));
            reader.ReadToDescendant("onPress");
            var restored = InputActionFactory.CreateByType(reader["type"]);
            restored.ReadXml(reader);

            // Assert
            Assert.IsInstanceOfType<NvanInputAction>(restored);
            Assert.AreEqual(original, restored);
        }

        [TestMethod]
        public void ReadXml_ShouldUseDefaults_WhenAttributesAreMissing()
        {
            // Arrange
            var reader = XmlReader.Create(new StringReader("<onPress type=\"NvanInputAction\" />"));
            reader.ReadToDescendant("onPress");
            var action = new NvanInputAction();

            // Act
            action.ReadXml(reader);

            // Assert
            Assert.AreEqual("", action.Path);
            Assert.AreEqual("$", action.Expression);
        }

        #endregion

        #region ConvertValue

        [TestMethod]
        [DataRow("1", 1.0)]
        [DataRow("0", 0.0)]
        [DataRow("24000", 24000.0)]
        [DataRow("-5", -5.0)]
        public void ConvertValue_ShouldReturnNumber_WhenValueIsNumeric(string value, double expected)
        {
            // Arrange
            // Act
            var result = NvanInputAction.ConvertValue(value);

            // Assert
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ConvertValue_ShouldReturnBool_WhenValueIsBoolText()
        {
            // Arrange
            // Act
            var result = NvanInputAction.ConvertValue("True");

            // Assert
            Assert.AreEqual(true, result);
        }

        [TestMethod]
        public void ConvertValue_ShouldReturnText_WhenValueIsNotNumeric()
        {
            // Arrange
            // Act
            var result = NvanInputAction.ConvertValue("LEPA");

            // Assert
            Assert.AreEqual("LEPA", result);
        }

        #endregion

        #region execute

        [TestMethod]
        public void Execute_ShouldWriteValue_WhenConnected()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            var action = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref("glare.fcu.ap1.pressed", 1.0), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldToggleCurrentValue_WhenExpressionUsesDollar()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            object current = 1.0;
            cache.Setup(c => c.TryReadDataref("overhead.elec.bat1.pressed", out current)).Returns(true);
            var action = new NvanInputAction { Path = "overhead.elec.bat1.pressed", Expression = "if($=1,0,1)" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref("overhead.elec.bat1.pressed", 0.0), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldIncrementEncoderCounter_WhenCurrentValueIsKnown()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            object current = 57.0;
            cache.Setup(c => c.TryReadDataref("glare.fcu.hdgKnob", out current)).Returns(true);
            var action = new NvanInputAction { Path = "glare.fcu.hdgKnob", Expression = "$+1" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref("glare.fcu.hdgKnob", 58.0), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldSkipWrite_WhenExpressionUsesDollarAndValueIsUnknown()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            object current = null;
            cache.Setup(c => c.TryReadDataref("glare.fcu.hdgKnob", out current)).Returns(false);
            var action = new NvanInputAction { Path = "glare.fcu.hdgKnob", Expression = "$+1" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        }

        [TestMethod]
        public void Execute_ShouldUseEventValue_WhenExpressionUsesAt()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            var action = new NvanInputAction { Path = "ctl.axis.thrustLever1", Expression = "@/1023" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 1023 }, null);

            // Assert
            cache.Verify(c => c.writeDataref("ctl.axis.thrustLever1", 1.0), Times.Once);
        }

        [TestMethod]
        public void Execute_ShouldNotWrite_WhenNotConnected()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(false);
            var action = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        }

        [TestMethod]
        public void Execute_ShouldNotWrite_WhenPathIsEmpty()
        {
            // Arrange
            var cache = new Mock<NvanCacheInterface>();
            cache.Setup(c => c.IsConnected()).Returns(true);
            var action = new NvanInputAction { Path = "", Expression = "1" };

            // Act
            action.execute(new CacheCollection { nvanCache = cache.Object }, new InputEventArgs { Value = 0 }, null);

            // Assert
            cache.Verify(c => c.writeDataref(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        }

        [TestMethod]
        public void Execute_ShouldNotThrow_WhenCacheIsMissing()
        {
            // Arrange
            var action = new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" };

            // Act
            action.execute(new CacheCollection(), new InputEventArgs { Value = 0 }, null);

            // Assert
            Assert.AreEqual("glare.fcu.ap1.pressed", action.Path);
        }

        #endregion
    }
}
