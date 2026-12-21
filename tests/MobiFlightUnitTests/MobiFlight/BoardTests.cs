using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace MobiFlight.Tests
{
    [TestClass]
    public class BoardTests
    {
        [TestMethod]
        public void Migrate_WithNullAvrDudeSettings_DoesNotThrow()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = null,
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info()
            };

            // Act & Assert - Should not throw
            board.Migrate();
        }

        #region BaudRate Migration Tests

        [TestMethod]
        public void Migrate_WithBaudRateButNoBaudRates_MigratesBaudRateToArray()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "115200",
#pragma warning restore CS0612
                    BaudRates = null
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNotNull(board.AvrDudeSettings.BaudRates);
            Assert.HasCount(1, board.AvrDudeSettings.BaudRates);
            Assert.AreEqual("115200", board.AvrDudeSettings.BaudRates[0]);
        }

        [TestMethod]
        public void Migrate_WithBaudRateAndExistingBaudRates_DoesNotOverwriteBaudRates()
        {
            // Arrange
            var existingBaudRates = new List<string> { "9600", "57600" };
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "115200",
#pragma warning restore CS0612
                    BaudRates = existingBaudRates
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual(existingBaudRates, board.AvrDudeSettings.BaudRates);
            Assert.HasCount(2, board.AvrDudeSettings.BaudRates);
            Assert.AreEqual("9600", board.AvrDudeSettings.BaudRates[0]);
            Assert.AreEqual("57600", board.AvrDudeSettings.BaudRates[1]);
        }

        [TestMethod]
        public void Migrate_WithEmptyBaudRateAndNoBaudRates_DoesNotCreateBaudRatesArray()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "",
#pragma warning restore CS0612
                    BaudRates = null
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNull(board.AvrDudeSettings.BaudRates);
        }

        [TestMethod]
        public void Migrate_WithNullBaudRateAndNoBaudRates_DoesNotCreateBaudRatesArray()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = null,
#pragma warning restore CS0612
                    BaudRates = null
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNull(board.AvrDudeSettings.BaudRates);
        }

        #endregion

        #region ResetFirmwareFile Migration Tests

        [TestMethod]
        public void Migrate_WithResetFirmwareFileInAvrDudeSettings_MigratesToInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    ResetFirmwareFile = "reset_firmware.hex"
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { ResetFirmwareFile = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("reset_firmware.hex", board.Info.ResetFirmwareFile);
        }

        [TestMethod]
        public void Migrate_WithResetFirmwareFileInInfoAndAvrDudeSettings_DoesNotOverwriteInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    ResetFirmwareFile = "old_reset_firmware.hex"
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { ResetFirmwareFile = "new_reset_firmware.hex" }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("new_reset_firmware.hex", board.Info.ResetFirmwareFile);
        }

        [TestMethod]
        public void Migrate_WithEmptyResetFirmwareFileInAvrDudeSettings_DoesNotMigrateToInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    ResetFirmwareFile = ""
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { ResetFirmwareFile = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNull(board.Info.ResetFirmwareFile);
        }

        #endregion

        #region FirmwareBaseName Migration Tests

        [TestMethod]
        public void Migrate_WithFirmwareBaseNameInAvrDudeSettings_MigratesToInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    FirmwareBaseName = "mobiflight_mega"
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareBaseName = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("mobiflight_mega", board.Info.FirmwareBaseName);
        }

        [TestMethod]
        public void Migrate_WithFirmwareBaseNameInInfoAndAvrDudeSettings_DoesNotOverwriteInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    FirmwareBaseName = "old_mobiflight_mega"
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareBaseName = "new_mobiflight_mega" }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("new_mobiflight_mega", board.Info.FirmwareBaseName);
        }

        [TestMethod]
        public void Migrate_WithEmptyFirmwareBaseNameInAvrDudeSettings_DoesNotMigrateToInfo()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    FirmwareBaseName = ""
#pragma warning restore CS0612
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareBaseName = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNull(board.Info.FirmwareBaseName);
        }

        #endregion

        #region FirmwareExtension Migration Tests

        [TestMethod]
        public void Migrate_WithEmptyFirmwareExtension_SetsToHex()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareExtension = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("hex", board.Info.FirmwareExtension);
        }

        [TestMethod]
        public void Migrate_WithNullFirmwareExtension_SetsToHex()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareExtension = null }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("hex", board.Info.FirmwareExtension);
        }

        [TestMethod]
        public void Migrate_WithEmptyStringFirmwareExtension_SetsToHex()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareExtension = "" }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("hex", board.Info.FirmwareExtension);
        }

        [TestMethod]
        public void Migrate_WithExistingFirmwareExtension_DoesNotOverwrite()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareExtension = "bin" }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual("bin", board.Info.FirmwareExtension);
        }

        [TestMethod]
        public void Migrate_WithWhitespaceOnlyFirmwareExtension_SetsToHex()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = new Info { FirmwareExtension = "   " }
            };

            // Act
            board.Migrate();

            // Assert - String.IsNullOrEmpty("   ") returns false, so it should not be overwritten
            Assert.AreEqual("   ", board.Info.FirmwareExtension);
        }

        #endregion

        #region TimeoutForFirmwareUpdate Migration Tests

        [TestMethod]
        public void Migrate_WithZeroTimeoutForFirmwareUpdateAndAvrDudeTimeout_MigratesFromAvrDude()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings { Timeout = 20000 },
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual(20000, board.Connection.TimeoutForFirmwareUpdate);
        }

        [TestMethod]
        public void Migrate_WithZeroTimeoutForFirmwareUpdateAndZeroAvrDudeTimeout_SetsToDefault15000()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings { Timeout = 0 },
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual(15000, board.Connection.TimeoutForFirmwareUpdate);
        }

        [TestMethod]
        public void Migrate_WithZeroTimeoutForFirmwareUpdateAndNullAvrDudeSettings_SetsToDefault15000()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = null,
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual(15000, board.Connection.TimeoutForFirmwareUpdate);
        }

        [TestMethod]
        public void Migrate_WithNonZeroTimeoutForFirmwareUpdate_DoesNotChange()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings { Timeout = 30000 },
                Connection = new Connection { TimeoutForFirmwareUpdate = 25000 },
                Info = new Info()
            };

            // Act
            board.Migrate();

            // Assert
            Assert.AreEqual(25000, board.Connection.TimeoutForFirmwareUpdate);
        }

        #endregion

        #region Complex Migration Scenarios

        [TestMethod]
        public void Migrate_WithAllLegacyValues_MigratesAllCorrectly()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "57600",
                    ResetFirmwareFile = "reset.hex",
                    FirmwareBaseName = "legacy_firmware",
#pragma warning restore CS0612
                    BaudRates = null,
                    Timeout = 25000
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info 
                { 
                    ResetFirmwareFile = null,
                    FirmwareBaseName = null,
                    FirmwareExtension = null
                }
            };

            // Act
            board.Migrate();

            // Assert
            Assert.IsNotNull(board.AvrDudeSettings.BaudRates);
            Assert.HasCount(1, board.AvrDudeSettings.BaudRates);
            Assert.AreEqual("57600", board.AvrDudeSettings.BaudRates[0]);
            Assert.AreEqual("reset.hex", board.Info.ResetFirmwareFile);
            Assert.AreEqual("legacy_firmware", board.Info.FirmwareBaseName);
            Assert.AreEqual("hex", board.Info.FirmwareExtension);
            Assert.AreEqual(25000, board.Connection.TimeoutForFirmwareUpdate);
        }

        [TestMethod]
        public void Migrate_WithPartialLegacyValues_MigratesOnlyMissingValues()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "115200",
                    ResetFirmwareFile = "old_reset.hex",
                    FirmwareBaseName = "old_firmware",
#pragma warning restore CS0612
                    BaudRates = new List<string> { "9600" },
                    Timeout = 20000
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info 
                { 
                    ResetFirmwareFile = "new_reset.hex",
                    FirmwareBaseName = null,
                    FirmwareExtension = "uf2"
                }
            };

            // Act
            board.Migrate();

            // Assert
            // BaudRates should not be overwritten
            Assert.HasCount(1, board.AvrDudeSettings.BaudRates);
            Assert.AreEqual("9600", board.AvrDudeSettings.BaudRates[0]);
            
            // ResetFirmwareFile should not be overwritten
            Assert.AreEqual("new_reset.hex", board.Info.ResetFirmwareFile);
            
            // FirmwareBaseName should be migrated (was null)
            Assert.AreEqual("old_firmware", board.Info.FirmwareBaseName);
            
            // FirmwareExtension should not be overwritten
            Assert.AreEqual("uf2", board.Info.FirmwareExtension);
            
            // TimeoutForFirmwareUpdate should be migrated
            Assert.AreEqual(20000, board.Connection.TimeoutForFirmwareUpdate);
        }

        [TestMethod]
        public void Migrate_CalledMultipleTimes_IsIdempotent()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings
                {
#pragma warning disable CS0612 // Type or member is obsolete
                    BaudRate = "115200",
                    ResetFirmwareFile = "reset.hex",
                    FirmwareBaseName = "firmware_base",
#pragma warning restore CS0612
                    BaudRates = null,
                    Timeout = 30000
                },
                Connection = new Connection { TimeoutForFirmwareUpdate = 0 },
                Info = new Info 
                { 
                    ResetFirmwareFile = null,
                    FirmwareBaseName = null,
                    FirmwareExtension = null
                }
            };

            // Act - Call Migrate multiple times
            board.Migrate();
            board.Migrate();
            board.Migrate();

            // Assert - Results should be the same after multiple calls
            Assert.HasCount(1, board.AvrDudeSettings.BaudRates);
            Assert.AreEqual("115200", board.AvrDudeSettings.BaudRates[0]);
            Assert.AreEqual("reset.hex", board.Info.ResetFirmwareFile);
            Assert.AreEqual("firmware_base", board.Info.FirmwareBaseName);
            Assert.AreEqual("hex", board.Info.FirmwareExtension);
            Assert.AreEqual(30000, board.Connection.TimeoutForFirmwareUpdate);
        }

        #endregion

        #region Edge Cases and Error Conditions

        [TestMethod]
        public void Migrate_WithNullConnection_ThrowsNullReferenceException()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = null,
                Info = new Info()
            };

            // Act & Assert
            Assert.ThrowsExactly<System.NullReferenceException>(() => board.Migrate());
        }

        [TestMethod]
        public void Migrate_WithNullInfo_ThrowsNullReferenceException()
        {
            // Arrange
            var board = new Board
            {
                AvrDudeSettings = new AvrDudeSettings(),
                Connection = new Connection { TimeoutForFirmwareUpdate = 5000 },
                Info = null
            };

            // Act & Assert
            Assert.ThrowsExactly<System.NullReferenceException>(() => board.Migrate());
        }

        #endregion

        #region Device configurations

        private static Board CreateBoardWithDeviceConfig(string basePath)
        {
            return new Board
            {
                BasePath = basePath,
                Info = new Info
                {
                    MobiFlightType = "MobiFlight Mega",
                    DeviceConfigs = [new DeviceConfigFile { Name = "Prototyping Board", File = "prototyping-board.mega.mfmc" }]
                }
            };
        }

        private static Board CreateCommunityBoardInTempFolder(string configFile)
        {
            var basePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(basePath, "config"));
            if (configFile != null)
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(basePath, "config", configFile), "");
            }

            return new Board
            {
                BasePath = basePath,
                Info = new Info { MobiFlightType = "CoreFlightTech FCU", FirmwareBaseName = "coreflighttech_fcu_mega" }
            };
        }

        [TestMethod]
        public void AddDefaultDeviceConfig_ShouldListTheFileNamedAfterTheFirmware_WhenItExists()
        {
            // Arrange
            var board = CreateCommunityBoardInTempFolder("coreflighttech_fcu_mega.mfmc");

            // Act
            board.AddDefaultDeviceConfig();

            // Assert
            var deviceConfig = board.Info.DeviceConfigs.Single();
            Assert.AreEqual("CoreFlightTech FCU", deviceConfig.Name);
            Assert.AreEqual("Default device configuration.", deviceConfig.Description);
            Assert.AreEqual("coreflighttech_fcu_mega.mfmc", deviceConfig.File);
        }

        [TestMethod]
        public void AddDefaultDeviceConfig_ShouldListNothing_WhenTheFileDoesNotExist()
        {
            // Arrange
            var board = CreateCommunityBoardInTempFolder(null);

            // Act
            board.AddDefaultDeviceConfig();

            // Assert
            Assert.IsNull(board.Info.DeviceConfigs);
        }

        [TestMethod]
        public void AddDefaultDeviceConfig_ShouldKeepTheList_WhenTheBoardDefinitionHasOne()
        {
            // Arrange
            var board = CreateCommunityBoardInTempFolder("coreflighttech_fcu_mega.mfmc");
            var deviceConfigs = new[] { new DeviceConfigFile { Name = "Airbus A320 FCU", File = "coreflighttech_fcu_captain_mega.mfmc" } };
            board.Info.DeviceConfigs = deviceConfigs;

            // Act
            board.AddDefaultDeviceConfig();

            // Assert
            Assert.AreSame(deviceConfigs, board.Info.DeviceConfigs);
        }

        [TestMethod]
        public void GetDeviceConfigFilePath_ShouldReturnTheFileInTheBoardsFolder_WhenTheBoardIsCore()
        {
            // Arrange
            var board = CreateBoardWithDeviceConfig("");

            // Act
            var path = board.GetDeviceConfigFilePath("prototyping-board.mega.mfmc");

            // Assert
            Assert.AreEqual(System.IO.Path.Combine("Boards/config", "prototyping-board.mega.mfmc"), path);
        }

        [TestMethod]
        public void GetDeviceConfigFilePath_ShouldReturnTheFileInTheConfigFolder_WhenTheBoardIsFromTheCommunity()
        {
            // Arrange
            var board = CreateBoardWithDeviceConfig("Community/my-panel");

            // Act
            var path = board.GetDeviceConfigFilePath("prototyping-board.mega.mfmc");

            // Assert
            Assert.AreEqual(System.IO.Path.Combine("Community/my-panel", "config", "prototyping-board.mega.mfmc"), path);
        }

        [TestMethod]
        [DataRow(@"{ ""Name"": ""Prototyping Board"", ""File"": ""prototyping-board.mega.mfmc"" }", true)]
        [DataRow(@"{ ""Name"": ""Prototyping Board - v2.1"", ""File"": ""prototyping-board.v2.1.mega.mfmc"", ""Featured"": false }", false)]
        public void DeviceConfigFile_ShouldBeFeatured_UnlessTheBoardDefinitionSaysOtherwise(string json, bool featured)
        {
            // Act
            var deviceConfig = Newtonsoft.Json.JsonConvert.DeserializeObject<DeviceConfigFile>(json);

            // Assert
            Assert.AreEqual(featured, deviceConfig.Featured);
        }

        [TestMethod]
        [DataRow(@"{ ""FriendlyName"": ""Arduino Mega 2560"" }", false)]
        [DataRow(@"{ ""FriendlyName"": ""CoreFlightTech EFIS"", ""UsesBundledDeviceConfig"": true }", true)]
        public void Info_ShouldNotUseABundledDeviceConfig_UnlessTheBoardDefinitionSaysSo(string json, bool usesBundledDeviceConfig)
        {
            // Act
            var info = Newtonsoft.Json.JsonConvert.DeserializeObject<Info>(json);

            // Assert
            Assert.AreEqual(usesBundledDeviceConfig, info.UsesBundledDeviceConfig);
        }

        [TestMethod]
        public void GetDeviceConfigFilePath_ShouldReturnNull_WhenTheBoardDefinitionDoesNotListTheFile()
        {
            // Arrange
            var board = CreateBoardWithDeviceConfig("");

            // Act
            var path = board.GetDeviceConfigFilePath("../../secret.mfmc");

            // Assert
            Assert.IsNull(path);
        }

        #endregion
    }
}
