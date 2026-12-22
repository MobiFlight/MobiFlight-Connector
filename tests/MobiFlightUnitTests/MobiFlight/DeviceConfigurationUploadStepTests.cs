using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Firmware;
using Moq;
using System.Linq;
using System.Threading.Tasks;

namespace MobiFlight.Tests
{
    [TestClass]
    public class DeviceConfigurationUploadStepTests
    {
        private Mock<MobiFlightModule> module;
        private Config uploadedConfig;

        [TestInitialize]
        public void Setup()
        {
            var board = new Board
            {
                Info = new Info { MobiFlightType = "MobiFlight Mega", FriendlyName = "Arduino Mega 2560" },
                Connection = new Connection { MessageSize = 64, EEPROMSize = 1024 }
            };
            module = new Mock<MobiFlightModule>("COM5", board) { CallBase = true };
            // the board has MobiFlight firmware
            module.Object.Version = "2.5.1";
            uploadedConfig = null;
            module.Setup(m => m.SaveConfig()).Returns(() =>
            {
                uploadedConfig = module.Object.Config;
                return true;
            });
            module.Setup(m => m.ResetBoard());
            module.Setup(m => m.LoadConfig());
        }

        private static Config CreateConfig(string moduleType = "MobiFlight Mega", params BaseDevice[] devices)
        {
            var config = new Config { ModuleType = moduleType, ModuleName = "Prototyping Board" };
            config.Items.AddRange(devices);
            return config;
        }

        [TestMethod]
        public async Task Create_ShouldFailWithoutUploading_WhenTheBoardIsNotConnected()
        {
            // Arrange
            module.Object.Serial = "SN-1";
            var step = DeviceConfigurationUploadStep.Create(module.Object, new MobiFlightCache(), () => CreateConfig());

            // Act
            var result = await step.Run();

            // Assert
            Assert.IsFalse(result);
            module.Verify(m => m.SaveConfig(), Times.Never);
        }

        [TestMethod]
        public void Upload_ShouldSaveTheDevicesThenResetAndReadTheBoard_WhenTheConfigurationFits()
        {
            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(devices: [new Button { Name = "Button 1", Pin = "2" }]));

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual("Button 1", uploadedConfig.Items.Single().Name);
            Assert.AreEqual("Prototyping Board", module.Object.Name);
            module.Verify(m => m.ResetBoard(), Times.Once);
            module.Verify(m => m.LoadConfig(), Times.Once);
        }

        [TestMethod]
        public void Upload_ShouldLeaveOutTheMultiplexerDriver_LikeTheClassicControllerSettings()
        {
            // Act
            DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(devices: [new Button { Name = "Button 1" }, new MultiplexerDriver()]));

            // Assert
            CollectionAssert.AreEqual(new[] { DeviceType.Button }, uploadedConfig.Items.Select(device => device.Type).ToArray());
        }

        [TestMethod]
        public void Upload_ShouldKeepTheNameAndRemoveAllDevices_WhenTheEditedConfigurationIsEmpty()
        {
            // Arrange
            module.Object.Name = "Overhead Panel";

            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, new Config());

            // Assert
            Assert.IsTrue(result);
            Assert.IsEmpty(uploadedConfig.Items);
            Assert.AreEqual("Overhead Panel", module.Object.Name);
        }

        [TestMethod]
        public void Upload_ShouldAcceptTheConfiguration_WhenAnOldFileHasNoType()
        {
            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(moduleType: "", devices: [new Button()]));

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void Upload_ShouldNotUpload_WhenTheConfigurationIsForAnotherType()
        {
            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(moduleType: "MobiFlight Uno", devices: [new Button()]));

            // Assert
            Assert.IsFalse(result);
            module.Verify(m => m.SaveConfig(), Times.Never);
        }

        [TestMethod]
        public void Upload_ShouldNotUpload_WhenTheConfigurationIsTooLongForTheBoard()
        {
            // Arrange
            module.Object.Board.Connection.EEPROMSize = 10;

            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(devices: [new Button { Name = "Button 1", Pin = "2" }]));

            // Assert
            Assert.IsFalse(result);
            module.Verify(m => m.SaveConfig(), Times.Never);
        }

        [TestMethod]
        public void Upload_ShouldFail_WhenTheBoardDoesNotSaveTheConfiguration()
        {
            // Arrange
            module.Setup(m => m.SaveConfig()).Returns(false);

            // Act
            var result = DeviceConfigurationUploadStep.Upload(module.Object, CreateConfig(devices: [new Button()]));

            // Assert
            Assert.IsFalse(result);
            module.Verify(m => m.LoadConfig(), Times.Once);
        }
    }
}
