using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;
using MobiFlight.Base;
using MobiFlight.Base.Migration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MobiFlightUnitTests.Base.Migration
{
    [TestClass]
    public class V0_11_OutputConfigItemDeviceMigrationTests
    {
        private const string StaleController = @"{ ""Name"": ""Mega"", ""Serial"": ""SN-1234"" }";
        private const string StaleLedModule = @"{ ""Type"": ""LedModule"", ""DisplayLedAddress"": ""Display"" }";

        private static JObject CreateDocument(string configItemJson)
        {
            return JObject.Parse($@"{{
                ""ConfigFiles"": [
                    {{
                        ""ConfigItems"": [ {configItemJson} ]
                    }}
                ]
            }}");
        }

        private static JObject GetConfigItem(JObject document)
        {
            return document["ConfigFiles"][0]["ConfigItems"][0] as JObject;
        }

        #region InputAction

        [TestMethod]
        [DataRow("ButtonInputConfig")]
        [DataRow("AnalogInputConfig")]
        public void Apply_ShouldRemoveControllerAndDevice_WhenDeviceTypeIsInputAction(string inputConfigProperty)
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""DeviceType"": ""InputAction"",
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule},
                ""{inputConfigProperty}"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            var configItem = GetConfigItem(result);
            Assert.IsNull(configItem["Controller"]);
            Assert.IsNull(configItem["Device"]);
            Assert.IsNotNull(configItem[inputConfigProperty]);
        }

        [TestMethod]
        public void Apply_ShouldResultInInputAction_WhenStaleControllerIsStoredAsModuleSerial()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""GUID"": ""11111111-1111-1111-1111-111111111111"",
                ""DeviceType"": ""InputAction"",
                ""ModuleSerial"": ""Mega/ SN-1234"",
                ""Device"": {StaleLedModule},
                ""ButtonInputConfig"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);
            var item = JsonConvert.DeserializeObject<IConfigItem>(GetConfigItem(result).ToString()) as OutputConfigItem;

            // Assert
            Assert.IsNotNull(item);
            Assert.IsNull(item.Controller);
            Assert.IsTrue(item.HasInputAction);
        }

        [TestMethod]
        public void Apply_ShouldResultInInputAction_WhenMigratedItemIsDeserialized()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""GUID"": ""11111111-1111-1111-1111-111111111111"",
                ""DeviceType"": ""InputAction"",
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule},
                ""ButtonInputConfig"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);
            var item = JsonConvert.DeserializeObject<IConfigItem>(GetConfigItem(result).ToString()) as OutputConfigItem;

            // Assert
            Assert.IsNotNull(item);
            Assert.IsTrue(item.HasInputAction);
        }

        #endregion

        #region Output device

        [TestMethod]
        [DataRow("Display Module")]
        [DataRow("Output")]
        [DataRow("-")]
        public void Apply_ShouldRemoveInputConfigs_WhenDeviceTypeIsNotInputAction(string deviceType)
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""DeviceType"": ""{deviceType}"",
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule},
                ""ButtonInputConfig"": {{}},
                ""AnalogInputConfig"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            var configItem = GetConfigItem(result);
            Assert.IsNull(configItem["ButtonInputConfig"]);
            Assert.IsNull(configItem["AnalogInputConfig"]);
            Assert.IsNotNull(configItem["Controller"]);
            Assert.IsNotNull(configItem["Device"]);
        }

        #endregion

        #region DeviceType and DeviceName

        [TestMethod]
        public void Apply_ShouldRemoveDeviceTypeAndDeviceName_WhenPresent()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""DeviceType"": ""Display Module"",
                ""DeviceName"": ""Display"",
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            var configItem = GetConfigItem(result);
            Assert.IsNull(configItem["DeviceType"]);
            Assert.IsNull(configItem["DeviceName"]);
        }

        [TestMethod]
        public void Apply_ShouldKeepControllerDeviceAndInputConfigs_WhenDeviceTypeIsNull()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""DeviceType"": null,
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule},
                ""ButtonInputConfig"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            var configItem = GetConfigItem(result);
            Assert.IsNotNull(configItem["Controller"]);
            Assert.IsNotNull(configItem["Device"]);
            Assert.IsNotNull(configItem["ButtonInputConfig"]);
            Assert.IsNull(configItem["DeviceType"]);
        }

        #endregion

        #region Other documents

        [TestMethod]
        public void Apply_ShouldNotTouchOutputConfigItem_WhenDeviceTypeIsMissing()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""Controller"": {StaleController},
                ""Device"": {StaleLedModule},
                ""ButtonInputConfig"": {{}}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            Assert.IsTrue(JToken.DeepEquals(document, result));
        }

        [TestMethod]
        public void Apply_ShouldNotTouchInputConfigItem_WhenDeviceTypeIsPresent()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""InputConfigItem"",
                ""DeviceType"": ""InputAction"",
                ""Controller"": {StaleController}
            }}");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            Assert.IsTrue(JToken.DeepEquals(document, result));
        }

        [TestMethod]
        public void Apply_ShouldNotModifyInputDocument_WhenMigrating()
        {
            // Arrange
            var document = CreateDocument($@"{{
                ""Type"": ""OutputConfigItem"",
                ""DeviceType"": ""InputAction"",
                ""Controller"": {StaleController},
                ""ButtonInputConfig"": {{}}
            }}");

            // Act
            V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            var configItem = GetConfigItem(document);
            Assert.IsNotNull(configItem["Controller"]);
            Assert.AreEqual("InputAction", configItem["DeviceType"].ToString());
        }

        [TestMethod]
        public void Apply_ShouldReturnDocument_WhenThereAreNoConfigFiles()
        {
            // Arrange
            var document = JObject.Parse(@"{ ""_version"": ""0.10"" }");

            // Act
            var result = V0_11_OutputConfigItemDeviceMigration.Apply(document);

            // Assert
            Assert.AreEqual("0.10", result["_version"].ToString());
        }

        #endregion
    }
}
