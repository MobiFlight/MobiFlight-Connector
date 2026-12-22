using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MobiFlight.Tests
{
    [TestClass]
    public class MobiFlightPinTests
    {
        [TestMethod]
        [DataRow("{ \"Pin\": 2 }", "2")]
        [DataRow("{ \"Pin\": 54, \"Name\": \"A0\" }", "A0")]
        public void SerializeObject_ShouldAlwaysContainTheName_ForTheFrontend(string boardDefinition, string expectedName)
        {
            // Arrange
            var pin = JsonConvert.DeserializeObject<MobiFlightPin>(boardDefinition);

            // Act
            var json = JObject.Parse(JsonConvert.SerializeObject(pin));

            // Assert
            Assert.AreEqual(expectedName, (string)json["Name"]);
        }
    }
}
