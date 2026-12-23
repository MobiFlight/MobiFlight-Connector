using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Outgoing;
using MobiFlight.Controllers;
using MobiFlight.Execution;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace MobiFlight.Tests
{
    [TestClass]
    public class ExecutionManagerTests
    {
        private ExecutionManager _executionManager;
        private Mock<XplaneCacheInterface> _mockXplaneCache;
        private Mock<SimConnectCacheInterface> _mockSimConnectCache;
        private Mock<FSUIPCCacheInterface> _mockFsuipcCache;
        private Mock<ProSimCacheInterface> _mockProSimCache;
        private Mock<IMessagePublisher> _mockMessagePublisher;
        private Action<string> _OnMessageReceivedCallback;

        private List<T> GetPublishedMessages<T>()
            where T : class
        {
            return _mockMessagePublisher.Invocations
                .Where(invocation => invocation.Method.Name == "Publish")
                .Select(invocation => invocation.Arguments[0])
                .OfType<T>()
                .ToList();
        }

        private void AssertRejectedUndoPreservesHistory(string expectedAction, Action assertProjectUnchanged)
        {
            var statesBefore = GetPublishedMessages<ConfigListUndoState>();

            Assert.IsNotEmpty(statesBefore);

            var historyBefore = statesBefore.Last();

            Assert.IsTrue(historyBefore.CanUndo);
            Assert.IsNotEmpty(historyBefore.History);
            Assert.AreEqual(expectedAction, historyBefore.History.Last());

            var notificationsBefore = GetPublishedMessages<Notification>()
                .Count(notification => notification.Event == "ConfigListUndoFailed");

            MessageExchange.Instance.Publish(new CommandUndoConfigList { Steps = 1 });
            assertProjectUnchanged();

            var statesAfter = GetPublishedMessages<ConfigListUndoState>();

            Assert.HasCount(statesBefore.Count, statesAfter, "A rejected Undo must not publish a changed history state.");

            var historyAfter = statesAfter.Last();

            Assert.IsTrue(historyAfter.CanUndo);

            CollectionAssert.AreEqual(historyBefore.History, historyAfter.History);

            Assert.AreEqual(historyBefore.HistoryStart, historyAfter.HistoryStart);

            var notificationsAfter = GetPublishedMessages<Notification>()
                .Where(notification => notification.Event == "ConfigListUndoFailed")
                .ToList();

            Assert.HasCount(notificationsBefore + 1, notificationsAfter);

            var lastNotification = notificationsAfter.Last();

            Assert.AreEqual(expectedAction, lastNotification.Context["Action"]);

            Assert.IsTrue(lastNotification.Context.ContainsKey("Reason"));

            Assert.IsFalse(string.IsNullOrWhiteSpace(lastNotification.Context["Reason"]));
        }

        [TestInitialize]
        public void Setup()
        {
            _mockXplaneCache = new Mock<XplaneCacheInterface>();
            _mockSimConnectCache = new Mock<SimConnectCacheInterface>();
            _mockFsuipcCache = new Mock<FSUIPCCacheInterface>();
            _mockProSimCache = new Mock<ProSimCacheInterface>();

            _executionManager = new ExecutionManager(
                IntPtr.Zero,
                _mockXplaneCache.Object,
                _mockSimConnectCache.Object,
                _mockFsuipcCache.Object,
                _mockProSimCache.Object);

            _mockMessagePublisher = new Mock<IMessagePublisher>();

            // Capture the callback passed to OnMessageReceived
            _mockMessagePublisher
                .Setup(p => p.OnMessageReceived(It.IsAny<Action<string>>()))
                .Callback<Action<string>>(callback =>
                {
                    _OnMessageReceivedCallback = callback;
                });

            // Set up the mock to serialize and pass the message to OnMessageReceived
            _mockMessagePublisher
                .Setup(p => p.Publish(It.IsAny<object>()))
                .Callback<object>(message =>
                {
                    var jsonMessage = JsonConvert.SerializeObject(new Message<object>(message.GetType().Name, message));
                    _OnMessageReceivedCallback?.Invoke(jsonMessage);
                });

            // Set the publisher, which should register the captured callback
            MessageExchange.Instance.SetPublisher(_mockMessagePublisher.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            // Dispose of the ExecutionManager to ensure proper cleanup
            _executionManager.Stop();
            _executionManager.Shutdown();
            _executionManager = null;
            MessageExchange.Instance.ClearSubscriptions();
        }

        [TestMethod]
        public void CommandAddConfigItem_WithoutInsertAfterGuid_AddsItemAtEnd()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            var message = new CommandAddConfigItem
            {
                Name = "New Input Config",
                Type = "InputConfig"
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(3, _executionManager.ConfigItems);
            Assert.AreSame(configItem1, _executionManager.ConfigItems[0]);
            Assert.AreSame(configItem2, _executionManager.ConfigItems[1]);
            var newItem = _executionManager.ConfigItems[2];
            Assert.IsInstanceOfType<InputConfigItem>(newItem);
            Assert.AreEqual("New Input Config", newItem.Name);
            Assert.IsTrue(newItem.Active);
        }

        [TestMethod]
        public void CommandAddConfigItem_WithInsertAfterGuid_InsertsItemAfterThatItem()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var configItem3 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2, configItem3 } });
            _executionManager.Project = project;

            var message = new CommandAddConfigItem
            {
                Name = "New Output Config",
                Type = "OutputConfig",
                InsertAfterGuid = configItem2.GUID
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(4, _executionManager.ConfigItems);
            Assert.AreSame(configItem1, _executionManager.ConfigItems[0]);
            Assert.AreSame(configItem2, _executionManager.ConfigItems[1]);
            var newItem = _executionManager.ConfigItems[2];
            Assert.IsInstanceOfType<OutputConfigItem>(newItem);
            Assert.AreEqual("New Output Config", newItem.Name);
            Assert.AreSame(configItem3, _executionManager.ConfigItems[3]);
        }

        [TestMethod]
        public void CommandAddConfigItem_WithInsertAfterGuidOfLastItem_AddsItemAtEnd()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            var message = new CommandAddConfigItem
            {
                Name = "New Output Config",
                Type = "OutputConfig",
                InsertAfterGuid = configItem2.GUID
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(3, _executionManager.ConfigItems);
            Assert.AreSame(configItem2, _executionManager.ConfigItems[1]);
            Assert.AreEqual("New Output Config", _executionManager.ConfigItems[2].Name);
        }

        [TestMethod]
        public void CommandAddConfigItem_WithUnknownInsertAfterGuid_AddsItemAtEnd()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString() };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            var message = new CommandAddConfigItem
            {
                Name = "New Output Config",
                Type = "OutputConfig",
                InsertAfterGuid = Guid.NewGuid().ToString()
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(3, _executionManager.ConfigItems);
            Assert.AreSame(configItem1, _executionManager.ConfigItems[0]);
            Assert.AreSame(configItem2, _executionManager.ConfigItems[1]);
            Assert.AreEqual("New Output Config", _executionManager.ConfigItems[2].Name);
        }

        [TestMethod]
        public void CommandConfigBulkAction_Delete_RemovesItems()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            var message = new CommandConfigBulkAction
            {
                Action = "delete",
                Items = new List<ConfigItem> { configItem1 }
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.DoesNotContain(configItem1, _executionManager.ConfigItems);
            Assert.Contains(configItem2, _executionManager.ConfigItems);
        }

        [TestMethod]
        public void CommandConfigBulkAction_Toggle_TogglesItems()
        {
            /// ---
            // Case 1: toggle false to true
            /// ----

            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            var message = new CommandConfigBulkAction
            {
                Action = "toggle",
                Items = new List<ConfigItem> { configItem1, configItem2 }
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.IsTrue(configItem1.Active);
            Assert.IsTrue(configItem2.Active);

            /// ---
            // Case 2: toggle true to false
            /// ----

            // Arrange
            configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true };
            configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true };
            project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            message = new CommandConfigBulkAction
            {
                Action = "toggle",
                Items = new List<ConfigItem> { configItem1, configItem2 }
            };

            // Act
            MessageExchange.Instance.Publish(message);

            /// ---
            // Case 3: toggle true to false
            /// ----

            // Assert
            Assert.IsFalse(configItem1.Active);
            Assert.IsFalse(configItem2.Active);

            // Arrange
            configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true };
            configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            message = new CommandConfigBulkAction
            {
                Action = "toggle",
                Items = new List<ConfigItem> { configItem1, configItem2 }
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.IsFalse(configItem1.Active);
            Assert.IsFalse(configItem2.Active);
        }

        [TestMethod]
        public void CommandUpdateConfigItem_Rename_RecordsAndUndoes()
        {
            // Arrange
            var original = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original Input",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);

            _executionManager.Project = project;

            var renamedItem = (InputConfigItem)original.Clone();
            renamedItem.Name = "Renamed Input";

            // Act
            MessageExchange.Instance.Publish(
                new CommandUpdateConfigItem
                {
                    Item = renamedItem,
                    Change = "rename"
                }
            );

            // Verify the new state.
            Assert.AreEqual("Renamed Input", file.ConfigItems[0].Name);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "rename" },
                history.History
            );

            // Undo
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // Verify restoration.
            Assert.AreEqual("Original Input", file.ConfigItems[0].Name);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);
        }

        [TestMethod]
        public void CommandConfigBulkAction_SingleToggle_RecordsAndUndoes()
        {
            // Arrange
            var original = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Test Input",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);

            _executionManager.Project = project;

            var toggledItem = (InputConfigItem)original.Clone();
            toggledItem.Active = false;

            // Act
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { original }
                }
            );

            // Verify the new state.
            Assert.IsFalse(file.ConfigItems[0].Active);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "Toggle" },
                history.History
            );

            // Undo
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // Verify restoration.
            Assert.IsTrue(file.ConfigItems[0].Active);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);
        }

        [TestMethod]
        public void CommandActiveConfigFile_Test()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem1, configItem2 } });
            _executionManager.Project = project;

            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);

            var message = new CommandActiveConfigFile
            {
                index = 1
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.AreEqual(1, _executionManager.ActiveConfigIndex);
        }

        [TestMethod]
        public void CommandConfigContextMenu_Duplicate_DuplicatesConfigItemCorrectly()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var firstConfigItemGuid = configItem1.GUID;

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "First Config",
                ConfigItems = { configItem1 }
            });

            _executionManager.Project = project;
            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);
            Assert.HasCount(1, project.ConfigFiles[0].ConfigItems);

            var message = new CommandConfigContextMenu
            {
                Action = CommandConfigContextMenuAction.duplicate,
                Item = project.ConfigFiles[0].ConfigItems.First() as ConfigItem
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(2, project.ConfigFiles[0].ConfigItems);
            Assert.AreEqual(firstConfigItemGuid, project.ConfigFiles[0].ConfigItems[0].GUID);
            Assert.AreNotEqual(firstConfigItemGuid, project.ConfigFiles[0].ConfigItems[1].GUID, "Duplicated config items must have unique IDs");
        }

        [TestMethod]
        public void CommandFileContextMenu_Remove_RemovesConfig()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "First Config",
                ConfigItems = { configItem1, configItem2 }
            });
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "Second Config",
                ConfigItems = { configItem1, configItem2 }
            });

            _executionManager.Project = project;

            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);

            var message = new CommandFileContextMenu
            {
                Action = CommandFileContextMenuAction.remove,
                Index = 1,
                File = project.ConfigFiles[1]
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(1, project.ConfigFiles);
            Assert.AreEqual("First Config", project.ConfigFiles[0].Label);
        }

        [TestMethod]
        public void UndoProfileAdded_WhenLastProfile_RestoresPreviousDeletedProfile()
        {
            // Arrange
            var originalProfile = new ConfigFile
            {
                Label = "Original profile"
            };

            var project = new Project();
            project.ConfigFiles.Add(originalProfile);

            _executionManager.Project = project;

            // Delete the original profile.
            MessageExchange.Instance.Publish(
                new CommandFileContextMenu
                {
                    Action = CommandFileContextMenuAction.remove,
                    Index = 0,
                    File = originalProfile
                }
            );

            Assert.HasCount(0, project.ConfigFiles);

            // Add a new profile.
            var newProfile = new ConfigFile
            {
                Label = "New profile"
            };

            _executionManager.RecordProfileAdded(newProfile, 0);
            project.ConfigFiles.Add(newProfile);

            Assert.HasCount(1, project.ConfigFiles);

            // Undo ProfileAdded.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // The newly added profile should be removed.
            Assert.HasCount(0, project.ConfigFiles);

            // ActiveConfigIndex must not become negative.
            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);

            // The earlier ProfileDeleted action must remain.
            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "ProfileDeleted" },
                history.History
            );

            // Undo ProfileDeleted.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // The original profile should be restored.
            Assert.HasCount(1, project.ConfigFiles);
            Assert.AreSame(originalProfile, project.ConfigFiles[0]);

            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);

            // No Undo failure should have occurred.
            var failures = GetPublishedMessages<Notification>()
                .Where(notification =>
                    notification.Event == "ConfigListUndoFailed")
                .ToList();

            Assert.HasCount(0, failures);
        }

        [TestMethod]
        public void CommandFileContextMenu_Rename_RenamesConfig()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "First Config",
                ConfigItems = { configItem1, configItem2 }
            });
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "Second Config",
                ConfigItems = { configItem1, configItem2 }
            });

            _executionManager.Project = project;

            Assert.AreEqual(0, _executionManager.ActiveConfigIndex);

            var message = new CommandFileContextMenu
            {
                Action = CommandFileContextMenuAction.rename,
                Index = 1,
                File = new ConfigFile
                {
                    Label = "Renamed Config",
                    ConfigItems = { configItem1, configItem2 }
                }
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(2, project.ConfigFiles);
            Assert.AreEqual("Renamed Config", project.ConfigFiles[1].Label);
        }

        [TestMethod]
        public void CommandFileContextMenu_Export_DoesNotChangeProject()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Active = false };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "First Config",
                ConfigItems = { configItem1 }
            });
            project.ConfigFiles.Add(new ConfigFile()
            {
                Label = "Second Config"
            });

            _executionManager.Project = project;

            var configHasChanged = false;
            _executionManager.OnConfigHasChanged += (sender, e) => configHasChanged = true;

            var message = new CommandFileContextMenu
            {
                Action = CommandFileContextMenuAction.export,
                Index = 1,
                File = project.ConfigFiles[1]
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(2, project.ConfigFiles);
            Assert.AreEqual("First Config", project.ConfigFiles[0].Label);
            Assert.AreEqual("Second Config", project.ConfigFiles[1].Label);
            Assert.IsFalse(configHasChanged, "Exporting a profile must not mark the project as changed");
        }

        [TestMethod]
        public void GetAvailableVariables_ReturnsVariablesFromActiveConfigFile()
        {
            // Arrange
            var variables1 = new Dictionary<string, MobiFlightVariable>
            {
                { "varA", new MobiFlightVariable() }
            };
            var variables2 = new Dictionary<string, MobiFlightVariable>
            {
                { "varB", new MobiFlightVariable() }
            };

            var ConfigItems1 = new List<IConfigItem>()
                {
                    new OutputConfigItem {
                        GUID = "1",
                        Active = true,
                        Name = "Output1",
                        Source = new VariableSource() {
                            MobiFlightVariable = new MobiFlightVariable() {
                                Name = "varA"
                            }
                        }
                    }
                };

            var ConfigItems2 = new List<IConfigItem>()
                {
                    new OutputConfigItem {
                        GUID = "1",
                        Active = true,
                        Name = "Output1",
                        Source = new VariableSource() {
                            MobiFlightVariable = new MobiFlightVariable() {
                                Name = "varB"
                            }
                        }
                    }
                };

            var configFile1 = new ConfigFile()
            {
                ConfigItems = ConfigItems1
            };

            var configFile2 = new ConfigFile()
            {
                ConfigItems = ConfigItems2
            };

            var project = new Project();
            project.ConfigFiles.Add(configFile1);
            project.ConfigFiles.Add(configFile2);

            _executionManager.Project = project;

            // Act
            var result = _executionManager.GetAvailableVariables();

            // Assert
            Assert.HasCount(1, result);
            Assert.IsTrue(result.ContainsKey("varA"));

            var message = new CommandActiveConfigFile
            {
                index = 1
            };

            // Act
            MessageExchange.Instance.Publish(message);

            result = _executionManager.GetAvailableVariables();

            // Assert
            Assert.HasCount(1, result);
            Assert.IsTrue(result.ContainsKey("varB"));
        }

        [TestMethod]
        public void CommandRefreshPresets_WhenProSimIsConnected_RefreshesBeforePublishingProSimDataRefDefinitions()
        {
            // Arrange
            var dataRefDescriptions = new Dictionary<string, DataRefDescription>
            {
                {
                    "aircraft/test/path",
                    new DataRefDescription
                    {
                        Name = "aircraft/test/path",
                        CanWrite = true,
                        DataType = "System.Boolean"
                    }
                }
            };
            var refreshCompletion = new TaskCompletionSource<bool>();
            var publishSignal = new ManualResetEventSlim(false);
            var calls = new List<string>();
            ProSimDataRefDefinitionUpdate publishedUpdate = null;

            _mockProSimCache.Setup(x => x.IsConnected()).Returns(true);
            _mockProSimCache
                .Setup(x => x.RefreshDataDefinitionsAsync())
                .Returns(() =>
                {
                    calls.Add("refresh");
                    return refreshCompletion.Task;
                });
            _mockProSimCache
                .Setup(x => x.GetDataRefDescriptions())
                .Returns(() =>
                {
                    calls.Add("get");
                    return dataRefDescriptions;
                });

            _mockMessagePublisher
                .Setup(publisher => publisher.Publish(It.IsAny<object>()))
                .Callback<object>(publishedMessage =>
                {
                    if (publishedMessage is ProSimDataRefDefinitionUpdate update)
                    {
                        calls.Add("publish");
                        publishedUpdate = update;
                        publishSignal.Set();
                    }

                    var jsonMessage = JsonConvert.SerializeObject(new Message<object>(publishedMessage.GetType().Name, publishedMessage));
                    _OnMessageReceivedCallback?.Invoke(jsonMessage);
                });

            var message = new CommandRefreshPresets
            {
                type = PresetType.PROSIM
            };

            // Act
            MessageExchange.Instance.Publish(message);

            Assert.IsFalse(publishSignal.Wait(50), "Definitions should not publish before the ProSim refresh completes.");
            refreshCompletion.SetResult(true);

            // Assert
            Assert.IsTrue(publishSignal.Wait(1000), "Definitions should publish after the ProSim refresh completes.");
            Assert.IsNotNull(publishedUpdate);
            Assert.AreSame(dataRefDescriptions, publishedUpdate.DataRefs);
            Assert.IsTrue(publishedUpdate.DataRefs.ContainsKey("aircraft/test/path"));
            CollectionAssert.AreEqual(new[] { "refresh", "get", "publish" }, calls);
            _mockProSimCache.Verify(x => x.RefreshDataDefinitionsAsync(), Times.Once);
        }

        [TestMethod]
        public void CommandRefreshPresets_WhenProSimIsDisconnected_DoesNotPublishStaleProSimDataRefDefinitions()
        {
            // Arrange
            _mockProSimCache.Setup(x => x.IsConnected()).Returns(false);

            var message = new CommandRefreshPresets
            {
                type = PresetType.PROSIM
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            _mockProSimCache.Verify(x => x.RefreshDataDefinitionsAsync(), Times.Never);
            _mockProSimCache.Verify(x => x.GetDataRefDescriptions(), Times.Never);
            _mockMessagePublisher.Verify(
                publisher => publisher.Publish(It.IsAny<ProSimDataRefDefinitionUpdate>()),
                Times.Never);
        }

        [TestMethod]
        public void CommandRefreshPresets_WhenProSimRefreshFailsWithEmptyCache_DoesNotPublishProSimDataRefDefinitions()
        {
            // Arrange
            _mockProSimCache.Setup(x => x.IsConnected()).Returns(true);
            _mockProSimCache.Setup(x => x.RefreshDataDefinitionsAsync()).Returns(Task.FromResult(false));
            _mockProSimCache
                .Setup(x => x.GetDataRefDescriptions())
                .Returns(new Dictionary<string, DataRefDescription>());

            var message = new CommandRefreshPresets
            {
                type = PresetType.PROSIM
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            _mockProSimCache.Verify(x => x.RefreshDataDefinitionsAsync(), Times.Once);
            _mockMessagePublisher.Verify(
                publisher => publisher.Publish(It.IsAny<ProSimDataRefDefinitionUpdate>()),
                Times.Never);
        }

        [TestMethod]
        public void CommandRefreshPresets_WhenProSimRefreshFailsWithCachedDefinitions_PublishesCachedDefinitions()
        {
            // Arrange
            var cachedDefinitions = new Dictionary<string, DataRefDescription>
            {
                {
                    "aircraft/test/path",
                    new DataRefDescription
                    {
                        Name = "aircraft/test/path",
                        CanWrite = true,
                        DataType = "System.Boolean"
                    }
                }
            };
            var publishSignal = new ManualResetEventSlim(false);
            ProSimDataRefDefinitionUpdate publishedUpdate = null;

            _mockProSimCache.Setup(x => x.IsConnected()).Returns(true);
            _mockProSimCache.Setup(x => x.RefreshDataDefinitionsAsync()).Returns(Task.FromResult(false));
            _mockProSimCache.Setup(x => x.GetDataRefDescriptions()).Returns(cachedDefinitions);

            _mockMessagePublisher
                .Setup(publisher => publisher.Publish(It.IsAny<object>()))
                .Callback<object>(publishedMessage =>
                {
                    if (publishedMessage is ProSimDataRefDefinitionUpdate update)
                    {
                        publishedUpdate = update;
                        publishSignal.Set();
                    }

                    var jsonMessage = JsonConvert.SerializeObject(new Message<object>(publishedMessage.GetType().Name, publishedMessage));
                    _OnMessageReceivedCallback?.Invoke(jsonMessage);
                });

            var message = new CommandRefreshPresets
            {
                type = PresetType.PROSIM
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.IsTrue(publishSignal.Wait(1000), "Cached definitions should be published as a fallback when the refresh fails.");
            Assert.IsNotNull(publishedUpdate);
            Assert.AreSame(cachedDefinitions, publishedUpdate.DataRefs);
            _mockProSimCache.Verify(x => x.RefreshDataDefinitionsAsync(), Times.Once);
        }

        [TestMethod]
        public void OnAircraftChanged_SimConnectCache_InvokesOnSimAircraftChanged()
        {
            const string aircraftName = "Cessna 172";

            _mockXplaneCache.Setup(x => x.IsConnected()).Returns(false);
            _mockFsuipcCache.Setup(x => x.IsConnected()).Returns(false);
            _mockSimConnectCache.Setup(x => x.IsConnected()).Returns(true);

            string eventAircraftName = "";

            _executionManager.OnSimAircraftChanged += (_, name) => eventAircraftName = name;

            _mockSimConnectCache.Raise(x => x.AircraftChanged += null, _mockSimConnectCache.Object, aircraftName);

            Assert.AreEqual(aircraftName, eventAircraftName);
        }

        [TestMethod]
        public void OnAircraftChanged_XPlaneCache_InvokesOnSimAircraftChanged()
        {
            const string aircraftName = "Airbus A330";

            _mockXplaneCache.Setup(x => x.IsConnected()).Returns(true);
            _mockFsuipcCache.Setup(x => x.IsConnected()).Returns(false);
            _mockSimConnectCache.Setup(x => x.IsConnected()).Returns(false);

            string eventAircraftName = "";

            _executionManager.OnSimAircraftChanged += (_, name) => eventAircraftName = name;

            _mockXplaneCache.Raise(x => x.AircraftChanged += null, _mockXplaneCache.Object, aircraftName);

            Assert.AreEqual(aircraftName, eventAircraftName);
        }

        [TestMethod]
        public void OnAircraftChanged_FSUIPCCache_InvokesOnSimAircraftChanged()
        {
            const string aircraftName = "Lockheed F-35";

            _mockXplaneCache.Setup(x => x.IsConnected()).Returns(false);
            _mockFsuipcCache.Setup(x => x.IsConnected()).Returns(true);
            _mockSimConnectCache.Setup(x => x.IsConnected()).Returns(false);

            string eventAircraftName = "";

            _executionManager.OnSimAircraftChanged += (_, name) => eventAircraftName = name;

            _mockFsuipcCache.Raise(x => x.AircraftChanged += null, _mockFsuipcCache.Object, aircraftName);

            Assert.AreEqual(aircraftName, eventAircraftName);
        }

        [TestMethod]
        public void OnAircraftChanged_FSUIPCAndXPlane_IgnoresFSUIPCAircraftName()
        {
            const string xPlaneAircraftName = "Airbus A320";
            const string fsuipcAircraftName = "A320";

            _mockXplaneCache.Setup(x => x.IsConnected()).Returns(true);
            _mockFsuipcCache.Setup(x => x.IsConnected()).Returns(true);
            _mockSimConnectCache.Setup(x => x.IsConnected()).Returns(false);

            string eventAircraftName = "";

            _executionManager.OnSimAircraftChanged += (_, name) => eventAircraftName = name;

            _mockXplaneCache.Raise(x => x.AircraftChanged += null, _mockXplaneCache.Object, xPlaneAircraftName);
            _mockFsuipcCache.Raise(x => x.AircraftChanged += null, _mockFsuipcCache.Object, fsuipcAircraftName);

            Assert.AreEqual(xPlaneAircraftName, eventAircraftName);
        }

        [TestMethod]
        public void OnAircraftChanged_FSUIPCAndSimConnect_IgnoresFSUIPCAircraftName()
        {
            const string simConnectAircraftName = "Airbus A320";
            const string fsuipcAircraftName = "A320";

            _mockXplaneCache.Setup(x => x.IsConnected()).Returns(false);
            _mockFsuipcCache.Setup(x => x.IsConnected()).Returns(true);
            _mockSimConnectCache.Setup(x => x.IsConnected()).Returns(true);

            string eventAircraftName = "";

            _executionManager.OnSimAircraftChanged += (_, name) => eventAircraftName = name;

            _mockSimConnectCache.Raise(x => x.AircraftChanged += null, _mockSimConnectCache.Object, simConnectAircraftName);
            _mockFsuipcCache.Raise(x => x.AircraftChanged += null, _mockFsuipcCache.Object, fsuipcAircraftName);

            Assert.AreEqual(simConnectAircraftName, eventAircraftName);
        }

        [TestMethod]
        public void mobiFlightCache_OnButtonPressed_LogMessageForInputEventPresent()
        {
            // Arrange
            var mockLogAppender = new Mock<ILogAppender>();
            Log.Instance.ClearAppenders();
            Log.Instance.AddAppender(mockLogAppender.Object);
            Log.Instance.Enabled = true;
            Log.Instance.Severity = LogSeverity.Info;

            // Create test input event args
            var inputEventArgs = new InputEventArgs
            {
                Controller = new Controller()
                {
                    Serial = "SN-000-001",
                    Name = "TestController",
                },
                Device = new DeviceReference()
                {
                    Name = "TestDevice:1",
                    Label = "Test Button",
                    Type = DeviceType.InputMultiplexer,
                },
                InputType = DeviceType.Button,
                Value = 1
            };

            var expectedLogMessage = $"{inputEventArgs.GetMsgEventLabel()}";

            // Use reflection to get the private method
            var methodInfo = typeof(ExecutionManager).GetMethod("mobiFlightCache_OnButtonPressed",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            Assert.IsNotNull(methodInfo, "mobiFlightCache_OnButtonPressed method should exist");

            // Act
            methodInfo.Invoke(_executionManager, new object[] { _mockXplaneCache.Object, inputEventArgs });

            // Assert
            mockLogAppender.Verify(
                appender => appender.log(expectedLogMessage, LogSeverity.Info),
                Times.Once,
                "Expected log message should be logged once with Info severity"
            );
        }

        [TestMethod]
        public void UpdateInputPreconditions_RemovesStatus_WhenPreconditionsAreEmpty()
        {
            var configItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "TestInput"
            };
            configItem.Status[ConfigItemStatusType.Precondition] = "not satisfied";
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem } });
            _executionManager.Project = project;

            var updateInputPreconditions = typeof(ExecutionManager).GetMethod("UpdateInputPreconditions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var updatedValuesField = typeof(ExecutionManager).GetField("updatedValues",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var updatedValues = (ConcurrentDictionary<string, IConfigItem>)updatedValuesField.GetValue(_executionManager);

            updateInputPreconditions.Invoke(_executionManager, null);

            Assert.IsFalse(configItem.Status.ContainsKey(ConfigItemStatusType.Precondition));
            Assert.IsTrue(updatedValues.ContainsKey(configItem.GUID));
        }

        [TestMethod]
        public void FrontendUpdateTimer_Execute_ConcurrentDictionaryModification_ShouldNotThrowInvalidOperationException()
        {
            // Arrange
            const int numberOfConcurrentThreads = 20;
            const int operationsPerThread = 25;
            var exceptions = new ConcurrentBag<Exception>();
            var tasks = new List<Task>();

            // Set up a project with some config items to ensure we have data to work with
            var configItem = new InputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true, Name = "TestInput" };
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { configItem } });
            _executionManager.Project = project;

            // Get references to private members using reflection
            var updatedValuesField = typeof(ExecutionManager).GetField("updatedValues",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var updatedValues = (ConcurrentDictionary<string, IConfigItem>)updatedValuesField.GetValue(_executionManager);

            var frontendUpdateMethod = typeof(ExecutionManager).GetMethod("FrontendUpdateTimer_Execute",
                BindingFlags.NonPublic | BindingFlags.Instance);

            // Act - Create the exact race condition that caused the original exception
            for (int i = 0; i < numberOfConcurrentThreads; i++)
            {
                var threadId = i;

                // Task 1: Simulate the frontend timer execution
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        for (int j = 0; j < operationsPerThread; j++)
                        {
                            // Add some test data to ensure the dictionary has content
                            var testItem = new InputConfigItem
                            {
                                GUID = $"frontend-{threadId}-{j}",
                                Active = true,
                                Name = $"FrontendTest{threadId}_{j}"
                            };

                            // Simulate adding data (like what happens in mobiFlightCache_OnButtonPressed)
                            lock (updatedValues)
                            {
                                updatedValues[testItem.GUID] = testItem;
                            }

                            // Execute the frontend timer method - this is where the original exception occurred
                            frontendUpdateMethod.Invoke(_executionManager, new object[] { null, EventArgs.Empty });

                            // Small delay to increase concurrency
                            if (j % 5 == 0) Thread.Sleep(1);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Unwrap TargetInvocationException to get the actual exception
                        var actualException = ex is TargetInvocationException tie ? tie.InnerException : ex;
                        exceptions.Add(actualException);
                    }
                }));

                // Task 2: Simulate other threads modifying updatedValues concurrently
                // This represents input events, config execution, etc.
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        for (int j = 0; j < operationsPerThread; j++)
                        {
                            var testItem = new InputConfigItem
                            {
                                GUID = $"concurrent-{threadId}-{j}",
                                Active = true,
                                Name = $"ConcurrentTest{threadId}_{j}"
                            };

                            // Add items to the dictionary
                            lock (updatedValues)
                            {
                                updatedValues[testItem.GUID] = testItem;
                            }

                            Thread.Sleep(1); // Small delay to increase chance of race condition

                            // Modify existing items
                            lock (updatedValues)
                            {
                                if (updatedValues.ContainsKey(testItem.GUID))
                                {
                                    updatedValues[testItem.GUID] = new InputConfigItem
                                    {
                                        GUID = testItem.GUID,
                                        Active = false,
                                        Name = $"Modified{threadId}_{j}"
                                    };
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        exceptions.Add(ex);
                    }
                }));
            }

            // Wait for all tasks to complete
            var allTasksCompleted = Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(30));

            // Assert
            Assert.IsTrue(allTasksCompleted, "All tasks should complete within the timeout period");

            // Check specifically for the InvalidOperationException that was originally thrown
            var collectionModifiedExceptions = exceptions
                .Where(ex => ex is InvalidOperationException &&
                            ex.Message.Contains("Collection was modified"))
                .ToList();

            Assert.IsEmpty(collectionModifiedExceptions,
                $"Should not throw 'Collection was modified' InvalidOperationException. " +
                $"Found {collectionModifiedExceptions.Count} such exceptions. " +
                $"This indicates the ToList() operation is not properly protected by the lock.");

            // Verify no other unexpected exceptions occurred
            if (exceptions.Any())
            {
                var exceptionSummary = string.Join("; ",
                    exceptions.GroupBy(e => e.GetType().Name)
                             .Select(g => $"{g.Key}: {g.Count()}"));
                Assert.Fail($"Unexpected exceptions occurred: {exceptionSummary}");
            }
        }

        [TestMethod]
        public void ExecuteConfig_WithNoControllersConnected_ShouldStillExecuteConfigItems()
        {
            // Arrange
            var outputConfigItem = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "TestOutput",
                Source = new VariableSource()
                {
                    MobiFlightVariable = new MobiFlightVariable() { Name = "TestVar", Number = 123.45 }
                },
                Device = new OutputConfig.CustomDevice() { CustomName = "TestDevice" }
            };

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                ConfigItems = { outputConfigItem }
            });
            _executionManager.Project = project;

            // Verify no controllers are connected
            Assert.IsFalse(_executionManager.ModulesAvailable(), "No MobiFlight modules and/or Arcaze Boards should be connected");
            Assert.IsFalse(_executionManager.GetJoystickManager().JoysticksConnected(), "No joysticks should be connected");
            Assert.IsFalse(_executionManager.GetMidiBoardManager().AreMidiBoardsConnected(), "No midi controllers should be connected.");

            // Set up the variable so the config item has data to read
            _executionManager.getMobiFlightModuleCache().SetMobiFlightVariable(
                new MobiFlightVariable() { Name = "TestVar", Number = 123.45 });

            // Get access to the updatedValues dictionary via reflection
            var updatedValuesField = typeof(ExecutionManager).GetField("updatedValues",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var updatedValues = (ConcurrentDictionary<string, IConfigItem>)updatedValuesField.GetValue(_executionManager);

            var initialUpdatedValuesCount = updatedValues.Count;

            // Act - Instead of relying on timer, directly call ExecuteConfig via reflection
            _executionManager.Start(); // This sets up the execution manager state

            // Use reflection to call the private ExecuteConfig method directly
            var executeConfigMethod = typeof(ExecutionManager).GetMethod("ExecuteConfig",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(executeConfigMethod, "ExecuteConfig method should exist");

            executeConfigMethod.Invoke(_executionManager, null);

            // Assert - The config item should be processed and cloned into updatedValues
            Assert.IsTrue(updatedValues.ContainsKey(outputConfigItem.GUID),
                "Config item should be cloned and added to updatedValues when processed");

            var clonedConfigItem = updatedValues[outputConfigItem.GUID] as OutputConfigItem;
            Assert.IsNotNull(clonedConfigItem, "Updated config item should be an OutputConfigItem");
            Assert.AreEqual("123.45", clonedConfigItem.Value,
                "Cloned config item should display the correct variable value");
            Assert.AreEqual("123.45", clonedConfigItem.RawValue,
                "Cloned config item should have the correct raw value");
        }

        [TestMethod]
        public void CommandResortConfigItem_MovesItemsBetweenFiles()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item1", Active = true };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item2", Active = true };
            var configItem3 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item3", Active = true };

            var sourceFile = new ConfigFile() { ConfigItems = { configItem1, configItem2 } };
            var targetFile = new ConfigFile() { ConfigItems = { configItem3 } };

            var project = new Project();
            project.ConfigFiles.Add(sourceFile);  // Index 0
            project.ConfigFiles.Add(targetFile);  // Index 1
            _executionManager.Project = project;

            var message = new CommandResortConfigItem
            {
                Items = new[] { new OutputConfigItem { GUID = configItem1.GUID } },
                SourceFileIndex = 0,
                TargetFileIndex = 1,
                NewIndex = 0
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(1, sourceFile.ConfigItems, "Source file should have one less item");
            Assert.HasCount(2, targetFile.ConfigItems, "Target file should have one more item");
            Assert.AreEqual(targetFile.ConfigItems[0].GUID, configItem1.GUID, "Item should be moved to target file at correct index");
            Assert.AreEqual(targetFile.ConfigItems[1].GUID, configItem3.GUID, "Existing item should be shifted down");
            Assert.DoesNotContain(configItem1, sourceFile.ConfigItems, "Item should be removed from source file");
            Assert.Contains(configItem2, sourceFile.ConfigItems, "Other items should remain in source file");
        }

        [TestMethod]
        public void CommandResortConfigItem_ReordersWithinSameFile()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item1", Active = true };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item2", Active = true };
            var configItem3 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item3", Active = true };

            var configFile = new ConfigFile() { ConfigItems = { configItem1, configItem2, configItem3 } };

            var project = new Project();
            project.ConfigFiles.Add(configFile);  // Index 0
            _executionManager.Project = project;

            // Move item2 to position 0 (before item1)
            var message = new CommandResortConfigItem
            {
                Items = new[] { new OutputConfigItem { GUID = configItem2.GUID } },
                SourceFileIndex = 0,
                TargetFileIndex = 0,  // Same file
                NewIndex = 0
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(3, configFile.ConfigItems, "File should still have same number of items");
            Assert.AreEqual(configFile.ConfigItems[0].GUID, configItem2.GUID, "Item2 should be moved to position 0");
            Assert.AreEqual(configFile.ConfigItems[1].GUID, configItem1.GUID, "Item1 should be shifted to position 1");
            Assert.AreEqual(configFile.ConfigItems[2].GUID, configItem3.GUID, "Item3 should remain at position 2");
        }

        [TestMethod]
        public void CommandResortConfigItem_HandlesMultipleItems()
        {
            // Arrange
            var configItem1 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item1", Active = true };
            var configItem2 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item2", Active = true };
            var configItem3 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item3", Active = true };
            var configItem4 = new OutputConfigItem { GUID = Guid.NewGuid().ToString(), Name = "Item4", Active = true };

            var sourceFile = new ConfigFile() { ConfigItems = { configItem1, configItem2, configItem3 } };
            var targetFile = new ConfigFile() { ConfigItems = { configItem4 } };

            var project = new Project();
            project.ConfigFiles.Add(sourceFile);  // Index 0
            project.ConfigFiles.Add(targetFile);  // Index 1
            _executionManager.Project = project;

            // Move multiple items (item1 and item3) to target file
            var message = new CommandResortConfigItem
            {
                Items = new[]
                {
                    new OutputConfigItem { GUID = configItem1.GUID },
                    new OutputConfigItem { GUID = configItem3.GUID }
                },
                SourceFileIndex = 0,
                TargetFileIndex = 1,
                NewIndex = 1  // Insert after configItem4
            };

            // Act
            MessageExchange.Instance.Publish(message);

            // Assert
            Assert.HasCount(1, sourceFile.ConfigItems, "Source file should have 2 less items");
            Assert.AreEqual(sourceFile.ConfigItems[0].GUID, configItem2.GUID, "Only item2 should remain in source file");

            Assert.HasCount(3, targetFile.ConfigItems, "Target file should have 2 more items");
            Assert.AreEqual(targetFile.ConfigItems[0].GUID, configItem4.GUID, "Original target item should remain at position 0");
            Assert.AreEqual(targetFile.ConfigItems[1].GUID, configItem1.GUID, "First moved item should be at position 1");
            Assert.AreEqual(targetFile.ConfigItems[2].GUID, configItem3.GUID, "Second moved item should be at position 2");
        }

        [TestMethod]
        public void ExecuteConfig_WithErrorInSingleConfig_ShouldContinueExecutingOtherConfigs()
        {
            // Arrange
            var variable1 = new MobiFlightVariable() { Name = "Var1", Number = 100 };
            var variable2 = new MobiFlightVariable() { Name = "Var2", Number = 200 };
            var variable3 = new MobiFlightVariable() { Name = "Var3", Number = 300 };

            var configItem1 = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Config1",
                Source = new VariableSource() { MobiFlightVariable = variable1 }
            };

            var configItem2 = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Config2_WithError",
                Source = new VariableSource() { MobiFlightVariable = variable2 },
                Controller = SerialNumber.CreateController("Test / SN-123"),
                Device = new OutputConfig.Output { Pin = "1" }
            };

            var configItem3 = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Config3",
                Source = new VariableSource() { MobiFlightVariable = variable3 }
            };

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                ConfigItems = { configItem1, configItem2, configItem3 }
            });
            _executionManager.Project = project;

            // Set up the variables in cache
            _executionManager.getMobiFlightModuleCache().SetMobiFlightVariable(variable1);
            _executionManager.getMobiFlightModuleCache().SetMobiFlightVariable(variable2);
            _executionManager.getMobiFlightModuleCache().SetMobiFlightVariable(variable3);

            // Start execution manager
            _executionManager.Start();

            // Use reflection to call ExecuteConfig directly
            var executeConfigMethod = typeof(ExecutionManager).GetMethod("ExecuteConfig",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(executeConfigMethod, "ExecuteConfig method should exist");

            // Get access to the updatedValues dictionary
            var updatedValuesField = typeof(ExecutionManager).GetField("updatedValues",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var updatedValues = (ConcurrentDictionary<string, IConfigItem>)updatedValuesField.GetValue(_executionManager);

            // Act
            executeConfigMethod.Invoke(_executionManager, null);

            // Assert
            // All three configs should be in updatedValues, showing they were all processed
            Assert.IsTrue(updatedValues.ContainsKey(configItem1.GUID), "Config1 should be processed");
            Assert.IsTrue(updatedValues.ContainsKey(configItem2.GUID), "Config2 (with error) should be processed");
            Assert.IsTrue(updatedValues.ContainsKey(configItem3.GUID), "Config3 should be processed");

            // Config1 and Config3 should have their values set correctly
            var updatedConfig1 = updatedValues[configItem1.GUID] as OutputConfigItem;
            var updatedConfig3 = updatedValues[configItem3.GUID] as OutputConfigItem;
            Assert.AreEqual("100", updatedConfig1.Value, "Config1 should have correct value");
            Assert.AreEqual("300", updatedConfig3.Value, "Config3 should have correct value");

            // Config2 should be processed even though it references a non-existent module
            // It won't have an error status because no module with that serial exists,
            // so ExecuteDisplay returns early without throwing
            var updatedConfig2 = updatedValues[configItem2.GUID] as OutputConfigItem;
            Assert.AreEqual("200", updatedConfig2.Value, "Config2 should have value from source");

            // Execution manager should still be running
            Assert.IsTrue(_executionManager.IsStarted(), "ExecutionManager should still be running after error");

            // Clean up
            _executionManager.Stop();
        }

        [TestMethod]
        public void ExecuteConfig_ChangedConfigItemBecomesEffectiveWithoutStopAndRun()
        {
            // Arrange - Input Config Item version #1
            var Controller = new Controller()
            {
                Serial = "SN-000-001",
                Name = "TestController",
            };

            var Device = new DeviceReference()
            {
                Name = "TestDevice:1",
                Label = "Test Button",
                Type = DeviceType.Button,
            };

            var configItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Test item version #1",
                Controller = Controller,
                Device = new Button() { Name = Device.Name },
                button = new InputConfig.ButtonInputConfig()
                {

                    onPress = new VariableInputAction()
                    {
                        Variable = new MobiFlightVariable() { Name = "Var1", Number = 100 },
                    }
                }
            };

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile()
            {
                ConfigItems = { configItem }
            });

            // Create test input event args
            var inputEventArgs = new InputEventArgs
            {
                Controller = Controller,
                Device = Device,
                InputType = DeviceType.Button,
                Value = (int)MobiFlightButton.InputEvent.PRESS
            };

            // Set up logging to verify expected log messages when config item is executed
            var mockLogAppender = new Mock<ILogAppender>();
            Log.Instance.ClearAppenders();
            Log.Instance.AddAppender(mockLogAppender.Object);
            Log.Instance.Enabled = true;
            Log.Instance.Severity = LogSeverity.Info;

            var expectedLogMessage = $"{Controller.Name} => Executing \"{configItem.Name}\". ({inputEventArgs.GetEventActionLabel()})";

            _executionManager.Project = project;

            // Use reflection to get the private method
            var methodInfo = typeof(ExecutionManager).GetMethod("mobiFlightCache_OnButtonPressed",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            Assert.IsNotNull(methodInfo, "mobiFlightCache_OnButtonPressed method should exist");

            // Start execution manager
            _executionManager.Start();

            // Act - Trigger the input event to execute the config item version #1
            methodInfo.Invoke(_executionManager, new object[] { _mockXplaneCache.Object, inputEventArgs });

            // Assert
            mockLogAppender.Verify(
                appender => appender.log(expectedLogMessage, LogSeverity.Info),
                Times.Once,
                "Expected log message should be logged once with Info severity"
            );

            // Update config item as real copy and updated values
            var newConfig = configItem.Clone() as InputConfigItem;
            newConfig.Name = "Test item version 2";

            // update expected log message for version #2
            expectedLogMessage = $"{Controller.Name} => Executing \"{newConfig.Name}\". ({inputEventArgs.GetEventActionLabel()})";

            // Apply the updated configuration
            _executionManager.HandleCommandUpdateConfigItem(newConfig);

            // Trigger the input event again to see if the updated config item is effective
            methodInfo.Invoke(_executionManager, new object[] { _mockXplaneCache.Object, inputEventArgs });

            // Assert
            mockLogAppender.Verify(
                appender => appender.log(expectedLogMessage, LogSeverity.Info),
                Times.Once,
                "Expected log message should be logged once with Info severity"
            );

            // Clean up
            _executionManager.Stop();
        }
        [TestMethod]
        public void Execute_WhenActionIsNotConfigured_DoesNotLogExecution()
        {
            // Arrange
            var controller = new Controller
            {
                Serial = "SN-000-001",
                Name = "TestController"
            };

            var device = new DeviceReference
            {
                Name = "TestDevice:1",
                Label = "Test Button",
                Type = DeviceType.Button
            };

            var configItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Active = true,
                Name = "Test config without action",
                Controller = controller,
                Device = new Button { Name = device.Name },

                // No onRelease action configured
                button = new InputConfig.ButtonInputConfig()
            };

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile
            {
                ConfigItems = { configItem }
            });

            var inputEventArgs = new InputEventArgs
            {
                Controller = controller,
                Device = device,
                InputType = DeviceType.Button,
                Value = (int)MobiFlightButton.InputEvent.RELEASE
            };

            var mockLogAppender = new Mock<ILogAppender>();

            Log.Instance.ClearAppenders();
            Log.Instance.AddAppender(mockLogAppender.Object);
            Log.Instance.Enabled = true;
            Log.Instance.Severity = LogSeverity.Info;

            _executionManager.Project = project;

            var methodInfo = typeof(ExecutionManager).GetMethod(
                "mobiFlightCache_OnButtonPressed",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);

            Assert.IsNotNull(methodInfo);

            _executionManager.Start();

            // Act
            // The RELEASE event has no configured action, so it should be skipped without logging execution.
            methodInfo.Invoke(
                _executionManager,
                new object[] { _mockXplaneCache.Object, inputEventArgs });

            // Assert
            mockLogAppender.Verify(
                appender => appender.log(
                    It.Is<string>(msg =>
                        msg.Contains($"Executing \"{configItem.Name}\"")),
                    LogSeverity.Info),
                Times.Never,
                "No execution log should be written when no action is configured."
            );

            _executionManager.Stop();
        }

        [TestMethod]
        public void ProjectChange_DuringInputEventExecutorsEnumeration_ShouldCompleteWithoutThrowing()
        {
            var configItem1 = new InputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true, Name = "Config1" };
            var configFile1 = new ConfigFile() { ConfigItems = { configItem1 } };
            var project1 = new Project();
            project1.ConfigFiles.Add(configFile1);
            _executionManager.Project = project1;

            var field = typeof(ExecutionManager).GetField("_inputEventExecutors", BindingFlags.NonPublic | BindingFlags.Instance);
            var initialExecutors = (ConcurrentDictionary<ConfigFile, InputEventExecutor>)field.GetValue(_executionManager);

            var result = initialExecutors.Count;
            Assert.AreEqual(1, result);

            using (var enumerator = initialExecutors.Values.GetEnumerator())
            {
                Assert.IsTrue(enumerator.MoveNext());
                var firstExecutor = enumerator.Current;

                var configItem2 = new InputConfigItem { GUID = Guid.NewGuid().ToString(), Active = true, Name = "Config2" };
                var configFile2 = new ConfigFile() { ConfigItems = { configItem2 } };
                var project2 = new Project();
                project2.ConfigFiles.Add(configFile2);

                _executionManager.Project = project2;

                Assert.IsFalse(enumerator.MoveNext());
                Assert.IsNotNull(firstExecutor);

                var newExecutors = (ConcurrentDictionary<ConfigFile, InputEventExecutor>)field.GetValue(_executionManager);
                Assert.AreSame(initialExecutors, newExecutors);

                var result2 = newExecutors.Count;
                Assert.AreEqual(1, result2);
                Assert.IsTrue(newExecutors.ContainsKey(configFile2));
                Assert.IsFalse(newExecutors.ContainsKey(configFile1));
            }
        }

        [TestMethod]
        public void InitInputEventExecutor_WithNoConfigFiles_ShouldReplaceWithEmptyDictionary()
        {
            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile());
            _executionManager.Project = project;

            var field = typeof(ExecutionManager).GetField("_inputEventExecutors", BindingFlags.NonPublic | BindingFlags.Instance);
            var result = ((ConcurrentDictionary<ConfigFile, InputEventExecutor>)field.GetValue(_executionManager)).Count;
            Assert.AreEqual(1, result);

            var emptyProject = new Project();
            _executionManager.Project = emptyProject;

            var executors = (ConcurrentDictionary<ConfigFile, InputEventExecutor>)field.GetValue(_executionManager);
            Assert.IsNotNull(executors);
            var result2 = executors.Count;
            Assert.AreEqual(0, result2);
        }

        [TestMethod]
        public void UndoToggle_MissingItem_PreservesHistory()
        {
            // Arrange
            var item = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Test Item",
                Active = true
            };

            var project = new Project();

            project.ConfigFiles.Add(new ConfigFile
            {
                ConfigItems = { item }
            });

            _executionManager.Project = project;

            var toggledItem = (OutputConfigItem)item.Clone();
            toggledItem.Active = false;

            // Record a Toggle action.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { item }
                }
            );

            Assert.IsFalse(project.ConfigFiles[0].ConfigItems[0].Active);

            // Simulate an unexpected external modification.
            project.ConfigFiles[0].ConfigItems.RemoveAt(0);

            // Act
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // Assert
            // The failed Undo must not alter the project.
            Assert.HasCount(0, project.ConfigFiles[0].ConfigItems);

            // The previous History must still exist.
            var lastUndoState = _mockMessagePublisher.Invocations
                .Where(invocation =>
                    invocation.Method.Name == "Publish")
                .Select(invocation => invocation.Arguments[0])
                .OfType<ConfigListUndoState>()
                .Last();

            Assert.IsTrue(lastUndoState.CanUndo);
            Assert.HasCount(1, lastUndoState.History);
            Assert.AreEqual("Toggle", lastUndoState.History[0]);
        }

        [TestMethod]
        public void UndoDelete_ConflictingGuid_PreservesHistory()
        {
            var original = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            // Record a Delete operation.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "delete",
                    Items = new List<ConfigItem> { original }
                }
            );

            Assert.HasCount(0, file.ConfigItems);

            // Simulate an external change that reuses the deleted GUID.
            var conflictingItem = new OutputConfigItem
            {
                GUID = original.GUID,
                Name = "Conflicting Item",
                Active = false
            };

            file.ConfigItems.Add(conflictingItem);

            AssertRejectedUndoPreservesHistory("Delete", () =>
                {
                    Assert.HasCount(1, file.ConfigItems);
                    Assert.AreSame(conflictingItem, file.ConfigItems[0]);
                    Assert.AreEqual("Conflicting Item", file.ConfigItems[0].Name);
                }
            );
        }

        [TestMethod]
        public void UndoBulkDelete_ConflictingGuid_PreservesHistory()
        {
            var itemA = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item A",
                Active = true
            };

            var itemB = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item B",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { itemA, itemB }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "delete",
                    Items = new List<ConfigItem>
                    {
                        itemA,
                        itemB
                    }
                }
            );

            Assert.HasCount(0, file.ConfigItems);

            // Create a conflict with only one deleted item.
            var conflictingItem = new OutputConfigItem
            {
                GUID = itemB.GUID,
                Name = "External Item",
                Active = true
            };

            file.ConfigItems.Add(conflictingItem);

            AssertRejectedUndoPreservesHistory("Delete", () =>
                {
                    // Neither item should be restored.
                    Assert.HasCount(1, file.ConfigItems);

                    Assert.AreSame(conflictingItem, file.ConfigItems[0]);

                    Assert.IsFalse(file.ConfigItems.Any(item => item.GUID == itemA.GUID));
                }
            );
        }

        [TestMethod]
        public void UndoAdd_MissingItem_PreservesHistory()
        {
            var file = new ConfigFile();

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            MessageExchange.Instance.Publish(
                new CommandAddConfigItem
                {
                    Type = "InputConfig",
                    Name = "New Input"
                }
            );

            Assert.HasCount(1, file.ConfigItems);

            // Simulate an external removal of the added item.
            file.ConfigItems.Clear();

            AssertRejectedUndoPreservesHistory("Add", () =>
                {
                    Assert.HasCount(0, file.ConfigItems);
                }
            );
        }

        [TestMethod]
        public void UndoDuplicate_MissingItem_PreservesHistory()
        {
            var original = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            MessageExchange.Instance.Publish(
                new CommandConfigContextMenu
                {
                    Action = CommandConfigContextMenuAction.duplicate,
                    Item = original
                }
            );

            Assert.HasCount(2, file.ConfigItems);

            var duplicated = file.ConfigItems.Single(
                item => item.GUID != original.GUID
            );

            // Simulate an external removal of the duplicated item.
            file.ConfigItems.Remove(duplicated);

            AssertRejectedUndoPreservesHistory("Duplicate", () =>
                {
                    Assert.HasCount(1, file.ConfigItems);

                    // The original item must remain untouched.
                    Assert.AreSame(original, file.ConfigItems[0]);
                }
            );
        }

        [TestMethod]
        public void UndoResort_TargetProfileChanged_PreservesHistory()
        {
            var itemA = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item A"
            };

            var itemB = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item B"
            };

            var itemC = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item C"
            };

            var sourceFile = new ConfigFile
            {
                Label = "Source",
                ConfigItems = { itemA, itemB }
            };

            var targetFile = new ConfigFile
            {
                Label = "Target",
                ConfigItems = { itemC }
            };

            var project = new Project();
            project.ConfigFiles.Add(sourceFile);
            project.ConfigFiles.Add(targetFile);

            _executionManager.Project = project;

            // Move Item A to the target profile.
            MessageExchange.Instance.Publish(
                new CommandResortConfigItem
                {
                    Items = new[] { new OutputConfigItem { GUID = itemA.GUID } },
                    SourceFileIndex = 0,
                    TargetFileIndex = 1,
                    NewIndex = 0
                }
            );

            Assert.HasCount(1, sourceFile.ConfigItems);
            Assert.HasCount(2, targetFile.ConfigItems);

            // Simulate an unexpected replacement of the target profile.
            var replacementFile = new ConfigFile
            {
                Label = "Replacement"
            };

            project.ConfigFiles[1] = replacementFile;

            AssertRejectedUndoPreservesHistory("Resort", () =>
                {
                    Assert.AreSame(replacementFile, project.ConfigFiles[1]);

                    Assert.HasCount(1, sourceFile.ConfigItems);
                    Assert.HasCount(0, replacementFile.ConfigItems);

                    // The failed Undo must not modify the original
                    // target object either.
                    Assert.HasCount(2, targetFile.ConfigItems);

                    Assert.AreEqual(itemA.GUID, targetFile.ConfigItems[0].GUID);
                }
            );
        }

        [TestMethod]
        public void UndoResort_GuidSetChanged_PreservesHistory()
        {
            var itemA = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item A"
            };

            var itemB = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item B"
            };

            var itemC = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Item C"
            };

            var file = new ConfigFile
            {
                ConfigItems = { itemA, itemB, itemC }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            // Move Item B before Item A.
            MessageExchange.Instance.Publish(
                new CommandResortConfigItem
                {
                    Items = new[] { new OutputConfigItem { GUID = itemB.GUID } },
                    SourceFileIndex = 0,
                    TargetFileIndex = 0,
                    NewIndex = 0
                }
            );

            CollectionAssert.AreEqual(
                new[] { itemB.GUID, itemA.GUID, itemC.GUID },
                file.ConfigItems.Select(item => item.GUID).ToArray()
            );

            // Simulate an unexpected external addition.
            var unexpectedItem = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Unexpected"
            };

            file.ConfigItems.Add(unexpectedItem);

            var orderBeforeUndo = file.ConfigItems.Select(item => item.GUID).ToArray();

            AssertRejectedUndoPreservesHistory("Resort", () =>
                {
                    var orderAfterUndo = file.ConfigItems.Select(item => item.GUID).ToArray();

                    // Failed Undo must not reorder any items.
                    CollectionAssert.AreEqual(orderBeforeUndo, orderAfterUndo);

                    Assert.HasCount(4, file.ConfigItems);
                }
            );
        }

        [TestMethod]
        public void UndoToggleAndItemEdited_RestoresItemsInReverseOrder()
        {
            // Arrange
            var original = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original Input",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);

            _executionManager.Project = project;

            int recordedActions = 0;
            int undoneActions = 0;

            _executionManager.OnConfigListActionRecorded += (sender, args) =>
            {
                recordedActions++;
            };

            _executionManager.OnConfigListActionUndone += (sender, args) =>
            {
                undoneActions++;
            };

            // Helper to verify the latest published Global History.
            void AssertHistory(params string[] expectedActions)
            {
                var states = GetPublishedMessages<ConfigListUndoState>();

                Assert.IsNotEmpty(states);

                var latestState = states.Last();

                CollectionAssert.AreEqual(expectedActions, latestState.History);

                Assert.AreEqual(expectedActions.Length > 0, latestState.CanUndo);

                Assert.AreEqual(0L, latestState.HistoryStart);
            }

            var toggledItem = (InputConfigItem)original.Clone();
            toggledItem.Active = false;

            // Toggle the original ConfigItem.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { original }
                }
            );

            Assert.IsFalse(file.ConfigItems[0].Active);
            Assert.AreEqual("Original Input", file.ConfigItems[0].Name);

            AssertHistory("Toggle");
            Assert.AreEqual(1, recordedActions);

            // Edit and Apply the ConfigItem.
            // The editor creates a modified copy instead of
            // mutating the committed ConfigItem directly.
            var editedItem = (InputConfigItem)file.ConfigItems[0].Clone();

            editedItem.Name = "Edited Input";

            // This is the real backend handler used by
            // CommandUpdateConfigItem when the user clicks Apply.
            _executionManager.HandleCommandUpdateConfigItem(editedItem);

            Assert.AreEqual("Edited Input", file.ConfigItems[0].Name);
            Assert.IsFalse(file.ConfigItems[0].Active);

            AssertHistory("Toggle", "ItemEdited");
            Assert.AreEqual(2, recordedActions);

            // Undo ItemEdited.
            int fullUpdatesBeforeUndo =
                GetPublishedMessages<ConfigValueFullUpdate>().Count;

            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // The original name must be restored.
            Assert.AreEqual("Original Input", file.ConfigItems[0].Name);

            // The earlier Toggle must remain applied.
            Assert.IsFalse(file.ConfigItems[0].Active);

            // Only ItemEdited should be removed from history.
            AssertHistory("Toggle");

            Assert.AreEqual(2, recordedActions);
            Assert.AreEqual(1, undoneActions);

            Assert.HasCount(
                fullUpdatesBeforeUndo + 1,
                GetPublishedMessages<ConfigValueFullUpdate>());

            // Undo Toggle.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 1
                }
            );

            // The original configuration must be fully restored.
            Assert.AreEqual("Original Input", file.ConfigItems[0].Name);
            Assert.IsTrue(file.ConfigItems[0].Active);

            Assert.AreEqual(original.GUID, file.ConfigItems[0].GUID);

            // Both actions have now been undone.
            AssertHistory();

            Assert.AreEqual(2, recordedActions);
            Assert.AreEqual(2, undoneActions);

            Assert.HasCount(
                fullUpdatesBeforeUndo + 2,
                GetPublishedMessages<ConfigValueFullUpdate>());

            // No undo failure should have occurred.
            var failureNotifications = GetPublishedMessages<Notification>()
                .Where(notification =>
                    notification.Event == "ConfigListUndoFailed")
                .ToList();

            Assert.HasCount(0, failureNotifications);
        }

        [TestMethod]
        public void UndoMultipleSteps_RestoresOriginalConfigItem()
        {
            // Arrange
            var original = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original Input",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { original }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);

            _executionManager.Project = project;

            var toggledItem = (InputConfigItem)original.Clone();
            toggledItem.Active = false;

            // Toggle
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { original }
                }
            );

            Assert.IsFalse(file.ConfigItems[0].Active);

            // Edit
            var editedItem = (InputConfigItem)file.ConfigItems[0].Clone();

            editedItem.Name = "Edited Input";

            _executionManager.HandleCommandUpdateConfigItem(editedItem);

            Assert.AreEqual("Edited Input", file.ConfigItems[0].Name);
            Assert.IsFalse(file.ConfigItems[0].Active);

            // Verify that both actions were recorded.
            var historyBeforeUndo = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(new[] { "Toggle", "ItemEdited" }, historyBeforeUndo.History);

            // Undo both actions in one command.
            int fullUpdatesBeforeUndo = GetPublishedMessages<ConfigValueFullUpdate>().Count;

            MessageExchange.Instance.Publish(
                new CommandUndoConfigList
                {
                    Steps = 2
                }
            );

            // Verify complete restoration.
            Assert.HasCount(1, file.ConfigItems);

            Assert.AreEqual("Original Input", file.ConfigItems[0].Name);

            Assert.IsTrue(file.ConfigItems[0].Active);

            Assert.AreEqual(original.GUID, file.ConfigItems[0].GUID);

            // Global History must now be empty.
            var historyAfterUndo =
                GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(historyAfterUndo.CanUndo);

            Assert.HasCount(0, historyAfterUndo.History);

            Assert.AreEqual(0L, historyAfterUndo.HistoryStart);

            // Each restored step must synchronize the frontend.
            Assert.HasCount(
                fullUpdatesBeforeUndo + 2,
                GetPublishedMessages<ConfigValueFullUpdate>());

            // No validation failure should have occurred.
            var failureNotifications = GetPublishedMessages<Notification>()
                .Where(notification =>
                    notification.Event == "ConfigListUndoFailed")
                .ToList();

            Assert.HasCount(0, failureNotifications);
        }

        [TestMethod]
        public void UndoDelete_RestoresOriginalItemAtOriginalIndex()
        {
            var first = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "First",
                Active = true
            };

            var deleted = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Deleted Item",
                Active = false
            };

            var last = new OutputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Last",
                Active = true
            };

            var file = new ConfigFile
            {
                ConfigItems = { first, deleted, last }
            };

            var project = new Project();
            project.ConfigFiles.Add(file);
            _executionManager.Project = project;

            // Delete the middle item.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "delete",
                    Items = new List<ConfigItem> { deleted }
                }
            );

            Assert.HasCount(2, file.ConfigItems);
            Assert.AreEqual(first.GUID, file.ConfigItems[0].GUID);
            Assert.AreEqual(last.GUID, file.ConfigItems[1].GUID);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "Delete" },
                history.History
            );

            // Undo deletion.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList { Steps = 1 }
            );

            // Verify original order and item properties.
            Assert.HasCount(3, file.ConfigItems);

            CollectionAssert.AreEqual(
                new[] { first.GUID, deleted.GUID, last.GUID },
                file.ConfigItems.Select(item => item.GUID).ToArray()
            );

            var restored = file.ConfigItems[1];

            Assert.AreEqual("Deleted Item", restored.Name);
            Assert.IsFalse(restored.Active);

            // Verify that Undo consumed the history entry.
            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);

            Assert.IsFalse(
                GetPublishedMessages<Notification>()
                    .Any(n => n.Event == "ConfigListUndoFailed")
            );
        }


        [TestMethod]
        public void CommandFileContextMenu_ProfileMove_UndoRestoresOriginalOrder()
        {
            // Arrange
            var profileA = new ConfigFile { Label = "Profile A" };
            var profileB = new ConfigFile { Label = "Profile B" };
            var profileC = new ConfigFile { Label = "Profile C" };

            var project = new Project();
            project.ConfigFiles.Add(profileA);
            project.ConfigFiles.Add(profileB);
            project.ConfigFiles.Add(profileC);

            _executionManager.Project = project;
            _executionManager.ActiveConfigIndex = 1;

            // Move Profile B to the right
            MessageExchange.Instance.Publish(
                new CommandFileContextMenu
                {
                    Action = CommandFileContextMenuAction.moveRight,
                    Index = 1,
                    File = profileB
                }
            );
            Assert.AreSame(profileA, project.ConfigFiles[0]);
            Assert.AreSame(profileC, project.ConfigFiles[1]);
            Assert.AreSame(profileB, project.ConfigFiles[2]);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "ProfileMoved" },
                history.History
            );

            // Simulate frontend selecting the moved profile.
            MessageExchange.Instance.Publish(
                new CommandActiveConfigFile
                {
                    index = 2
                }
            );

            // Undo the move.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList { Steps = 1 }
            );
            // Assert that the original order is restored.
            Assert.AreSame(profileA, project.ConfigFiles[0]);
            Assert.AreSame(profileB, project.ConfigFiles[1]);
            Assert.AreSame(profileC, project.ConfigFiles[2]);
        }

        private Project CreateProjectWithThreeProfiles(
            out ConfigFile profileA,
            out ConfigFile profileB,
            out ConfigFile profileC)
        {
            profileA = new ConfigFile { Label = "Profile A" };
            profileB = new ConfigFile { Label = "Profile B" };
            profileC = new ConfigFile { Label = "Profile C" };

            var project = new Project();
            project.ConfigFiles.Add(profileA);
            project.ConfigFiles.Add(profileB);
            project.ConfigFiles.Add(profileC);

            _executionManager.Project = project;
            return project;
        }

        [TestMethod]
        public void CommandFileContextMenu_ProfileMoveToIndex_MovesProfileAndCanBeUndone()
        {
            // Arrange
            var project = CreateProjectWithThreeProfiles(
                out var profileA, out var profileB, out var profileC);
            _executionManager.ActiveConfigIndex = 0;

            // Act: drag Profile A from the first to the last position
            MessageExchange.Instance.Publish(
                new CommandFileContextMenu
                {
                    Action = CommandFileContextMenuAction.move,
                    Index = 0,
                    TargetIndex = 2,
                    File = profileA
                }
            );

            // Assert
            Assert.AreSame(profileB, project.ConfigFiles[0]);
            Assert.AreSame(profileC, project.ConfigFiles[1]);
            Assert.AreSame(profileA, project.ConfigFiles[2]);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();
            CollectionAssert.AreEqual(
                new[] { "ProfileMoved" },
                history.History
            );

            // Simulate frontend selecting the moved profile.
            MessageExchange.Instance.Publish(
                new CommandActiveConfigFile
                {
                    index = 2
                }
            );

            // Undo restores the original order
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList { Steps = 1 }
            );
            Assert.AreSame(profileA, project.ConfigFiles[0]);
            Assert.AreSame(profileB, project.ConfigFiles[1]);
            Assert.AreSame(profileC, project.ConfigFiles[2]);
        }

        [TestMethod]
        public void CommandFileContextMenu_ProfileMoveToIndex_MovesProfileToTheLeft()
        {
            // Arrange
            var project = CreateProjectWithThreeProfiles(
                out var profileA, out var profileB, out var profileC);

            // Act: drag Profile C from the last to the first position
            MessageExchange.Instance.Publish(
                new CommandFileContextMenu
                {
                    Action = CommandFileContextMenuAction.move,
                    Index = 2,
                    TargetIndex = 0,
                    File = profileC
                }
            );

            // Assert
            Assert.AreSame(profileC, project.ConfigFiles[0]);
            Assert.AreSame(profileA, project.ConfigFiles[1]);
            Assert.AreSame(profileB, project.ConfigFiles[2]);
        }

        [TestMethod]
        [DataRow(null, DisplayName = "Missing target index")]
        [DataRow(1, DisplayName = "Same index")]
        [DataRow(-1, DisplayName = "Target index below range")]
        [DataRow(3, DisplayName = "Target index above range")]
        public void CommandFileContextMenu_ProfileMoveToIndex_IgnoresInvalidTargetIndex(int? targetIndex)
        {
            // Arrange
            var project = CreateProjectWithThreeProfiles(
                out var profileA, out var profileB, out var profileC);

            // Act
            MessageExchange.Instance.Publish(
                new CommandFileContextMenu
                {
                    Action = CommandFileContextMenuAction.move,
                    Index = 1,
                    TargetIndex = targetIndex,
                    File = profileB
                }
            );

            // Assert: order unchanged, nothing recorded for undo
            Assert.AreSame(profileA, project.ConfigFiles[0]);
            Assert.AreSame(profileB, project.ConfigFiles[1]);
            Assert.AreSame(profileC, project.ConfigFiles[2]);
            Assert.IsFalse(
                GetPublishedMessages<ConfigListUndoState>()
                    .Any(state => state.History?.Contains("ProfileMoved") == true)
            );
        }

        [TestMethod]
        public void ExecuteTestOn_AppliesActiveModifiersToTestValue()
        {
            var cfg = new OutputConfigItem
            {
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 }
            };
            cfg.Modifiers.Items.Add(new Modifier.Transformation { Active = true, Expression = "$*100" });
            cfg.Modifiers.Items.Add(new Modifier.Transformation { Active = false, Expression = "$+5" });

            _executionManager.ExecuteTestOn(cfg);

            Assert.AreEqual("1", cfg.RawValue, "RawValue should be the unmodified test value");
            Assert.AreEqual("100", cfg.Value, "Value should have only the active modifiers applied, once");
        }

        [TestMethod]
        public void ExecuteTestOn_UsesTestValueOfConfigReferences()
        {
            // Arrange
            var referenced = new OutputConfigItem { GUID = "guid-ref", Active = true, Value = "1000" };
            var cfg = new OutputConfigItem
            {
                GUID = "guid-test",
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 }
            };
            cfg.ConfigRefs.Add(new ConfigRef { Active = true, Ref = referenced.GUID, Placeholder = "#", TestValue = "5" });
            cfg.Modifiers.Items.Add(new Modifier.Transformation { Active = true, Expression = "$+#" });

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile() { ConfigItems = { referenced, cfg } });
            _executionManager.Project = project;

            // Act
            _executionManager.ExecuteTestOn(cfg);

            // Assert
            Assert.AreEqual("6", cfg.Value, "The reference should use its test value, not its current value");
            Assert.AreEqual("1000", referenced.Value, "The referenced config itself should not change");
        }

        [TestMethod]
        public void ExecuteTestOn_IgnoresReferencesToDeletedConfigs()
        {
            // Arrange
            var cfg = new OutputConfigItem
            {
                GUID = "guid-test",
                TestValue = new ConnectorValue { type = FSUIPCOffsetType.Float, Float64 = 1 }
            };
            cfg.ConfigRefs.Add(new ConfigRef { Active = true, Ref = "deleted-guid", Placeholder = "#", TestValue = "5" });

            // Act
            _executionManager.ExecuteTestOn(cfg);

            // Assert
            Assert.AreEqual("1", cfg.Value);
        }

            private static OutputConfigItem CreateTestTarget(IDeviceConfig device, string serial = "SN-1", string guid = "guid-1")
        {
            return new OutputConfigItem
            {
                GUID = guid,
                Controller = new Controller { Name = "Board", Serial = serial },
                Device = device
            };
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeTrue_WhenOutputIsUnchanged()
        {
            var previous = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1", Brightness = 255 });
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1", Brightness = 255 });

            Assert.IsTrue(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenPinChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1", Brightness = 255 });
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 2", Brightness = 255 });

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenBrightnessOfOutputChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1", Brightness = 255 });
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1", Brightness = 100 });

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenControllerChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1" }, serial: "SN-1");
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1" }, serial: "SN-2");

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenGuidChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1" }, guid: "guid-1");
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1" }, guid: "guid-2");

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenDeviceTypeChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Servo { Address = "Servo 1" });
            var next = CreateTestTarget(new OutputConfig.Stepper { Address = "Servo 1" });

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeTrue_WhenStepperSettingsChangeOnSameStepper()
        {
            var previous = CreateTestTarget(new OutputConfig.Stepper { Address = "Stepper 1", Speed = 100 });
            var next = CreateTestTarget(new OutputConfig.Stepper { Address = "Stepper 1", Speed = 200 });

            Assert.IsTrue(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenStepperChanges()
        {
            var previous = CreateTestTarget(new OutputConfig.Stepper { Address = "Stepper 1" });
            var next = CreateTestTarget(new OutputConfig.Stepper { Address = "Stepper 2" });

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(previous, next));
        }

        [TestMethod]
        public void IsSameTestTarget_ShouldBeFalse_WhenNoTestIsRunning()
        {
            var next = CreateTestTarget(new OutputConfig.Output { Pin = "Output 1" });

            Assert.IsFalse(ExecutionManager.IsSameTestTarget(null, next));
        }


        [TestMethod]
        public void CancelLastProfileMerge_RestoresProjectAndPreservesPreviousUndoHistory()
        {
            // Arrange: Create a project with one profile.
            var originalItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original Input",
                Active = true
            };

            var originalProfile = new ConfigFile
            {
                Label = "Original Profile",
                ConfigItems = { originalItem }
            };

            var project = new Project();
            project.ConfigFiles.Add(originalProfile);

            _executionManager.Project = project;

            // Record an existing Global Undo action.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { originalItem }
                }
            );

            Assert.IsFalse(originalProfile.ConfigItems[0].Active);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "Toggle" },
                history.History
            );

            // Simulate a merge being recorded.
            var mergedProfile = new ConfigFile
            {
                Label = "Imported Profile"
            };

            _executionManager.RecordProfileMerged(
                new List<ConfigFile> { mergedProfile }
            );

            // Simulate the merge changing the project.
            project.ConfigFiles.Add(mergedProfile);

            originalProfile.ConfigItems[0].Name =
                "Modified During Merge";

            Assert.HasCount(2, project.ConfigFiles);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "Toggle", "ProfileMerged" },
                history.History
            );

            // Act: Simulate a failure after merge recording.
            _executionManager.CancelLastProfileMerge();

            // Assert: The imported profile must be removed.
            Assert.HasCount(1, project.ConfigFiles);
            Assert.AreSame(originalProfile, project.ConfigFiles[0]);

            // The original profile contents must be restored.
            Assert.HasCount(1, originalProfile.ConfigItems);

            Assert.AreEqual(
                "Original Input",
                originalProfile.ConfigItems[0].Name
            );

            // The earlier Toggle operation must remain applied.
            Assert.IsFalse(originalProfile.ConfigItems[0].Active);

            // Only ProfileMerged should be removed from History.
            history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(
                new[] { "Toggle" },
                history.History
            );

            Assert.IsTrue(history.CanUndo);
            Assert.AreEqual(0L, history.HistoryStart);

            // The restored project must be published to the frontend.
            var publishedProjects = GetPublishedMessages<Project>();

            Assert.IsNotEmpty(publishedProjects);
            Assert.AreSame(project, publishedProjects.Last());

            // The earlier Undo action must still work.
            MessageExchange.Instance.Publish(
                new CommandUndoConfigList { Steps = 1 }
            );

            Assert.IsTrue(originalProfile.ConfigItems[0].Active);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);
        }

        [TestMethod]
        public void ProjectChange_ClearsUndoHistory()
        {
            // Arrange
            var originalItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "Original Item",
                Active = true
            };

            var originalProfile = new ConfigFile
            {
                Label = "Original Profile",
                ConfigItems = { originalItem }
            };

            var originalProject = new Project();
            originalProject.ConfigFiles.Add(originalProfile);

            _executionManager.Project = originalProject;

            // Record an Undo Entry.
            MessageExchange.Instance.Publish(
                new CommandConfigBulkAction
                {
                    Action = "toggle",
                    Items = new List<ConfigItem> { originalItem }
                });

            Assert.IsFalse(originalProfile.ConfigItems[0].Active);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsTrue(history.CanUndo);

            CollectionAssert.AreEqual(new[] { "Toggle" }, history.History);

            // Create a different project with the same item GUID.
            var newItem = new InputConfigItem
            {
                GUID = originalItem.GUID,
                Name = "New Project Item",
                Active = false
            };

            var newProfile = new ConfigFile{ Label = "New Profile", ConfigItems = { newItem } };

            var newProject = new Project();
            newProject.ConfigFiles.Add(newProfile);

            // Act
            _executionManager.Project = newProject;

            // Assert
            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);
            Assert.AreEqual(0L, history.HistoryStart);

            // Undo must not restore anything from the previous project.
            MessageExchange.Instance.Publish(new CommandUndoConfigList{ Steps = 1 });

            Assert.AreSame(newProject, _executionManager.Project);

            Assert.HasCount(1, newProfile.ConfigItems);
            Assert.AreSame(newItem, newProfile.ConfigItems[0]);

            Assert.AreEqual("New Project Item", newProfile.ConfigItems[0].Name);

            Assert.IsFalse(newProfile.ConfigItems[0].Active);

            // The previous project must also remain unchanged.
            Assert.IsFalse(originalProfile.ConfigItems[0].Active);
        }

        [TestMethod]
        public void CancelLastProfileMerge_AfterProjectChange_DoesNotModifyProject()
        {
            // Arrange
            var originalProfile = new ConfigFile{ Label = "Original Profile" };

            var originalProject = new Project();
            originalProject.ConfigFiles.Add(originalProfile);

            _executionManager.Project = originalProject;

            var mergedProfile = new ConfigFile{ Label = "Merged Profile" };

            _executionManager.RecordProfileMerged(new List<ConfigFile> { mergedProfile });

            originalProject.ConfigFiles.Add(mergedProfile);

            var history = GetPublishedMessages<ConfigListUndoState>().Last();

            CollectionAssert.AreEqual(new[] { "ProfileMerged" }, history.History);

            var newItem = new InputConfigItem
            {
                GUID = Guid.NewGuid().ToString(),
                Name = "New Item",
                Active = true
            };

            var newProfile = new ConfigFile
            {
                Label = "New Profile",
                ConfigItems = { newItem }
            };

            var secondProfile = new ConfigFile{ Label = "Second Profile" };

            var newProject = new Project();

            newProject.ConfigFiles.Add(newProfile);
            newProject.ConfigFiles.Add(secondProfile);

            _executionManager.Project = newProject;

            // Act
            _executionManager.CancelLastProfileMerge();

            // Assert
            Assert.AreSame(newProject, _executionManager.Project);

            Assert.HasCount(2, newProject.ConfigFiles);

            Assert.AreSame(newProfile, newProject.ConfigFiles[0]);
            Assert.AreSame(secondProfile, newProject.ConfigFiles[1]);

            Assert.HasCount(1, newProfile.ConfigItems);
            Assert.AreSame(newItem, newProfile.ConfigItems[0]);

            Assert.AreEqual("New Item", newItem.Name);
            Assert.IsTrue(newItem.Active);

            // The previous project must remain unchanged.
            Assert.HasCount(2, originalProject.ConfigFiles);

            Assert.AreSame(mergedProfile, originalProject.ConfigFiles[1]);

            history = GetPublishedMessages<ConfigListUndoState>().Last();

            Assert.IsFalse(history.CanUndo);
            Assert.HasCount(0, history.History);
        }

        #region PublishConnectedDevices

        [TestMethod]
        public void PublishConnectedDevices_ShouldListKnownControllersAsDisconnected_WhenTheyAreNotDetected()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, []);
            store.RegisterDetectedController("MI-1", "X-TOUCH MINI", ControllerType.Midi, []);
            store.SetEnabled("MI-1", false);
            _executionManager.ControllerSettings = store;

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            var joystick = controllers.Single(c => c.Serial == "JS-1");
            Assert.AreEqual("Alpha Flight Controls", joystick.Name);
            Assert.AreEqual(ConnectionStatus.Disconnected, joystick.ConnectionStatus);
            Assert.IsTrue(joystick.Enabled);

            var midiBoard = controllers.Single(c => c.Serial == "MI-1");
            Assert.AreEqual(ConnectionStatus.Disconnected, midiBoard.ConnectionStatus);
            Assert.IsFalse(midiBoard.Enabled);
        }

        [TestMethod]
        public void PublishConnectedDevices_ShouldListMobiFlightBoardAsDisconnected_WhenItWasDetectedBefore()
        {
            // Arrange
            var json = "{}";
            _executionManager.ControllerSettings = new ControllerSettingsStore(() => json, updated => json = updated);

            var board = new Mock<MobiFlightModule>("COM7", new Board { Info = new Info { FriendlyName = "Arduino Mega 2560" } }) { CallBase = true };
            board.Setup(m => m.Name).Returns("Overhead Panel");
            board.Setup(m => m.Serial).Returns("SN-1");
            typeof(MobiFlightModule).GetField("_config", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(board.Object, new Firmware.Config());

            var detectedBoards = new List<MobiFlightModule> { board.Object };
            UseMobiFlightCache(detectedBoards);

            _executionManager.PublishConnectedDevices();
            detectedBoards.Clear();

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            var disconnectedBoard = controllers.Single(c => c.Serial == "SN-1");
            Assert.AreEqual("Overhead Panel", disconnectedBoard.Name);
            Assert.AreEqual(ConnectionStatus.Disconnected, disconnectedBoard.ConnectionStatus);
        }

        [TestMethod]
        public void PublishConnectedDevices_ShouldShowTheDeviceConfigurationWithoutMultiplexerDriver_WhenAMobiFlightBoardIsConnected()
        {
            // Arrange
            var json = "{}";
            _executionManager.ControllerSettings = new ControllerSettingsStore(() => json, updated => json = updated);

            var board = new Mock<MobiFlightModule>("COM7", new Board { Info = new Info { FriendlyName = "Arduino Mega 2560" } }) { CallBase = true };
            board.Setup(m => m.Name).Returns("Overhead Panel");
            board.Setup(m => m.Serial).Returns("SN-1");
            var config = new Firmware.Config("1.22.Battery master:14.30.40.41.42.43.2.Switches:");
            typeof(MobiFlightModule).GetField("_config", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(board.Object, config);
            UseMobiFlightCache([board.Object]);

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            var items = controllers.Single(c => c.Serial == "SN-1").DeviceConfiguration.Items;
            CollectionAssert.AreEqual(new[] { "Battery master", "Switches" }, items.Select(item => item.Name).ToArray());
            var multiplexer = (Firmware.InputMultiplexer)items[1];
            CollectionAssert.AreEqual(new[] { "40", "41", "42", "43" }, multiplexer.Selector.PinSx);
            Assert.IsTrue(config.Items.Any(item => item.Type == DeviceType.MultiplexerDriver));
        }

        [TestMethod]
        public void GetSupportedCustomDevices_ShouldReturnOnlyTheDefinitionsTheBoardSupports()
        {
            // Arrange
            var board = new Board { Info = new Info { CustomDeviceTypes = ["KAV_FCU", "KAV_EFIS"] } };
            var definitions = new[] { "KAV_EFIS", "MOBIFLIGHT_GNC255", "KAV_FCU" }
                .Select(type => new CustomDevices.CustomDevice { Info = new CustomDevices.Info { Type = type } });

            // Act
            var supported = ExecutionManager.GetSupportedCustomDevices(board, definitions);

            // Assert
            CollectionAssert.AreEqual(new[] { "KAV_EFIS", "KAV_FCU" }, supported.Select(definition => definition.Info.Type).ToArray());
        }

        [TestMethod]
        public void GetSupportedCustomDevices_ShouldReturnNull_WhenTheBoardSupportsNone()
        {
            var definitions = new[] { new CustomDevices.CustomDevice { Info = new CustomDevices.Info { Type = "KAV_FCU" } } };

            Assert.IsNull(ExecutionManager.GetSupportedCustomDevices(new Board { Info = new Info() }, definitions));
            Assert.IsNull(ExecutionManager.GetSupportedCustomDevices(null, definitions));
        }

        [TestMethod]
        public void PublishConnectedDevices_ShouldShowThePinsAndLimitsOfTheBoard_WhenAMobiFlightBoardIsConnected()
        {
            // Arrange
            var json = "{}";
            _executionManager.ControllerSettings = new ControllerSettingsStore(() => json, updated => json = updated);

            var boardDefinition = new Board
            {
                Info = new Info { FriendlyName = "Arduino Mega 2560" },
                Pins = [new MobiFlightPin { Pin = 2, isPWM = true }, new MobiFlightPin { Pin = 20, isI2C = true }],
                ModuleLimits = new ModuleLimits { MaxButtons = 68 }
            };
            var board = new Mock<MobiFlightModule>("COM7", boardDefinition) { CallBase = true };
            board.Setup(m => m.Name).Returns("Overhead Panel");
            board.Setup(m => m.Serial).Returns("SN-1");
            typeof(MobiFlightModule).GetField("_config", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(board.Object, new Firmware.Config());
            UseMobiFlightCache([board.Object]);

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controller = GetPublishedMessages<ConnectedControllers>().Last().Controllers.Single(c => c.Serial == "SN-1");
            CollectionAssert.AreEqual(new uint[] { 2, 20 }, controller.Pins.Select(pin => pin.Pin).ToArray());
            Assert.AreEqual(68, controller.ModuleLimits.MaxButtons);
        }

        [TestMethod]
        public void PublishConnectedDevices_ShouldListNoDisconnectedControllers_WhenNoneWereSeenBefore()
        {
            // Arrange
            var json = "{}";
            _executionManager.ControllerSettings = new ControllerSettingsStore(() => json, updated => json = updated);

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            Assert.IsEmpty(controllers.Where(c => c.ConnectionStatus == ConnectionStatus.Disconnected));
        }

        [TestMethod]
        public async Task PublishConnectedDevices_ShouldShowTheFirmwareJob_WhenAJobFailedForTheController()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, []);
            store.RegisterDetectedController("SN-2", "Radio Panel", ControllerType.MobiFlight, []);
            _executionManager.ControllerSettings = store;
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            await _executionManager.FirmwareJobs.RunAsync("SN-1", [new FirmwareJobStep("UpdateFirmware", () => Task.FromResult(false))]);

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            var expected = new FirmwareJob { Serial = "SN-1", Step = "UpdateFirmware", StepNumber = 1, StepCount = 1, Failed = true };
            Assert.AreEqual(expected, controllers.Single(c => c.Serial == "SN-1").FirmwareJob);
            Assert.IsNull(controllers.Single(c => c.Serial == "SN-2").FirmwareJob);
        }

        [TestMethod]
        public void CreatePortControllers_ShouldListCompatibleIgnoredAndBusyPorts_WhenTheyHaveNoMobiFlightFirmware()
        {
            // Arrange
            List<MobiFlightModuleInfo> detectedModules =
            [
                new() { Port = "COM3", Type = "Arduino Mega 2560", Name = "Arduino Mega 2560", Board = CreateBoard("Arduino Mega 2560"), HardwareId = @"USB\VID_2341&PID_0042\7533131313335190D0C1" },
                new() { Port = "COM7", Type = MobiFlightModule.TYPE_IGNORED, Name = "Ignored Device at Port COM7", Board = CreateBoard("Arduino Pro Micro") },
                new() { Port = "COM4", Type = "MobiFlight Mega", Name = "My Board", Serial = "SN-1", Version = "2.5.0" },
                new() { Port = "COM5", Type = MobiFlightModule.TYPE_BUSYPORT, Name = "Controller in use by other app", Board = CreateBoard("Arduino Nano"), ConnectionStatus = ConnectionStatus.Busy },
                new() { Port = "COM6", Type = MobiFlightModule.TYPE_BUSYPORT, Name = "Controller not responding", Board = CreateBoard("Arduino Uno"), ConnectionStatus = ConnectionStatus.NotResponding },
                new() { Port = "E:\\", Type = "Raspberry Pi Pico", Name = "Raspberry Pi Pico" },
            ];

            // Act
            var controllers = ExecutionManager.CreatePortControllers(detectedModules, new Dictionary<string, ControllerSettingsEntry>());

            // Assert
            Assert.HasCount(4, controllers);

            var compatible = controllers.Single(c => c.Serial == "PORT-COM3");
            Assert.AreEqual("Arduino Mega 2560", compatible.Name);
            Assert.AreEqual("COM3", compatible.Port);
            Assert.AreEqual(ConnectionStatus.Detected, compatible.ConnectionStatus);
            Assert.IsTrue(compatible.Enabled);
            Assert.AreEqual("2341", compatible.VendorId);
            Assert.AreEqual("0042", compatible.ProductId);

            var ignored = controllers.Single(c => c.Serial == "PORT-COM7");
            Assert.AreEqual("Arduino Pro Micro", ignored.Name);
            Assert.AreEqual("COM7", ignored.Port);
            Assert.AreEqual(ConnectionStatus.Detected, ignored.ConnectionStatus);
            Assert.IsFalse(ignored.Enabled);
            Assert.IsNull(ignored.VendorId);
            Assert.IsNull(ignored.ProductId);

            var busy = controllers.Single(c => c.Serial == "PORT-COM5");
            Assert.AreEqual("Arduino Nano", busy.Name);
            Assert.AreEqual(ConnectionStatus.Busy, busy.ConnectionStatus);
            Assert.IsTrue(busy.Enabled);

            var notResponding = controllers.Single(c => c.Serial == "PORT-COM6");
            Assert.AreEqual("Arduino Uno", notResponding.Name);
            Assert.AreEqual(ConnectionStatus.NotResponding, notResponding.ConnectionStatus);
            Assert.IsTrue(notResponding.Enabled);
        }

        [TestMethod]
        public void CreatePortControllers_ShouldListABoardInBootloaderMode_WithTheFirmwareForItsUsbDrive()
        {
            // Arrange
            BoardDefinitions.LoadDefinitions();
            var pico = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight RaspiPico");
            List<MobiFlightModuleInfo> detectedModules =
            [
                new() { Port = "E:\\", Type = "Raspberry Pico", Name = "Raspberry Pico", Board = pico, HardwareId = "RPI-RP2" },
            ];

            // Act
            var controllers = ExecutionManager.CreatePortControllers(detectedModules, new Dictionary<string, ControllerSettingsEntry>());

            // Assert
            var drive = controllers.Single();
            Assert.AreEqual("PORT-E:\\", drive.Serial);
            Assert.AreEqual("E:\\", drive.Port);
            Assert.AreEqual("Raspberry Pico", drive.Name);
            Assert.AreEqual(ConnectionStatus.Detected, drive.ConnectionStatus);
            CollectionAssert.Contains(drive.FirmwareOptions.Select(o => o.MobiFlightType).ToList(), "MobiFlight RaspiPico");
            Assert.IsFalse(drive.CanBeDisabled);
        }

        [TestMethod]
        [DataRow(0x2341, "2341")]
        [DataRow(0x42, "0042")]
        [DataRow(0, null)]
        public void ToUsbIdHex_ShouldFormatTheIdLikeTheSerialPortMonitor(int id, string expected)
        {
            Assert.AreEqual(expected, ExecutionManager.ToUsbIdHex(id));
        }

        [TestMethod]
        [DataRow("COM7", "SN-1", "Overhead Panel")]
        [DataRow("COM8", "PORT-COM7", "Arduino Mega 2560")]
        public void CreatePortControllers_ShouldShowTheDisabledBoard_WhenItWasLastSeenAtTheIgnoredPort(string lastPort, string expectedSerial, string expectedName)
        {
            // Arrange
            List<MobiFlightModuleInfo> detectedModules =
            [
                new() { Port = "COM7", Type = MobiFlightModule.TYPE_IGNORED, Board = CreateBoard("Arduino Mega 2560") },
            ];
            var knownControllers = new Dictionary<string, ControllerSettingsEntry>
            {
                ["SN-1"] = new() { Name = "Overhead Panel", Type = ControllerType.MobiFlight, Enabled = false, Port = lastPort }
            };

            // Act
            var controllers = ExecutionManager.CreatePortControllers(detectedModules, knownControllers);

            // Assert
            var ignoredPort = controllers.Single();
            Assert.AreEqual(expectedSerial, ignoredPort.Serial);
            Assert.AreEqual(expectedName, ignoredPort.Name);
            Assert.IsFalse(ignoredPort.Enabled);
        }

        [TestMethod]
        public void PublishConnectedDevices_ShouldListDisabledMobiFlightBoardAsDisconnectedAtItsLastPort_WhenItIsNotConnected()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, [], "COM7");
            store.SetEnabled("SN-1", false);
            _executionManager.ControllerSettings = store;

            // Act
            _executionManager.PublishConnectedDevices();

            // Assert
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            var board = controllers.Single(c => c.Serial == "SN-1");
            Assert.AreEqual("Overhead Panel", board.Name);
            Assert.AreEqual("COM7", board.Port);
            Assert.AreEqual(ConnectionStatus.Disconnected, board.ConnectionStatus);
            Assert.IsFalse(board.Enabled);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void SetSerialPortControllerEnabled_ShouldChangeTheLastPort_WhenTheMobiFlightBoardIsDisconnected(bool enabled)
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, [], "COM7");
            store.SetEnabled("SN-1", !enabled);
            _executionManager.ControllerSettings = store;
            var cache = UseMobiFlightCache([]);

            // Act
            var result = _executionManager.SetSerialPortControllerEnabled("SN-1", enabled);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(enabled, store.GetAll()["SN-1"].Enabled);
            cache.Verify(c => c.SetPortIgnored("COM7", !enabled), Times.Once);
        }

        [TestMethod]
        public void SetSerialPortControllerEnabled_ShouldReturnFalse_WhenThePortOfTheBoardIsUnknown()
        {
            // Arrange
            var json = "{}";
            _executionManager.ControllerSettings = new ControllerSettingsStore(() => json, updated => json = updated);
            var cache = UseMobiFlightCache([]);

            // Act
            var result = _executionManager.SetSerialPortControllerEnabled("SN-1", false);

            // Assert
            Assert.IsFalse(result);
            cache.Verify(c => c.SetPortIgnored(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, false)]
        public void ModuleConnected_ShouldIgnoreTheNewPort_WhenTheBoardIsDisabled(bool enabled, bool expectedIgnored)
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, [], "COM7");
            store.SetEnabled("SN-1", enabled);
            _executionManager.ControllerSettings = store;
            var cache = UseMobiFlightCache([]);

            var board = new Mock<MobiFlightModule>("COM8", new Board { Info = new Info { FriendlyName = "Arduino Mega 2560" } }) { CallBase = true };
            board.Setup(m => m.Name).Returns("Overhead Panel");
            board.Setup(m => m.Serial).Returns("SN-1");
            var moduleConnected = typeof(ExecutionManager).GetMethod("ModuleCache_ModuleConnected", BindingFlags.NonPublic | BindingFlags.Instance);

            // Act
            moduleConnected.Invoke(_executionManager, [board.Object, EventArgs.Empty]);

            // Assert
            cache.Verify(c => c.SetPortIgnored("COM8", true), expectedIgnored ? Times.Once() : Times.Never());
            Assert.AreEqual(enabled, store.GetAll()["SN-1"].Enabled);
            Assert.AreEqual(expectedIgnored ? "COM8" : "COM7", store.GetAll()["SN-1"].Port);
        }

        /// <summary>
        /// Replaces the MobiFlight cache that the execution manager creates itself
        /// </summary>
        private Mock<MobiFlightCache> UseMobiFlightCache(List<MobiFlightModule> detectedBoards)
        {
            var cache = new Mock<MobiFlightCache> { CallBase = true };
            cache.Setup(c => c.GetModules()).Returns(() => detectedBoards);
            cache.Setup(c => c.SetPortIgnored(It.IsAny<string>(), It.IsAny<bool>()));
            typeof(ExecutionManager).GetField("mobiFlightCache", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(_executionManager, cache.Object);
            return cache;
        }

        private static Board CreateBoard(string friendlyName)
        {
            return new Board { Info = new Info { FriendlyName = friendlyName } };
        }

        private static Board CreateInstallableBoard(string mobiFlightType, string friendlyName, string basePath = "", bool canInstallFirmware = true, string latestFirmwareVersion = "3.1.4")
        {
            return new Board
            {
                BasePath = basePath,
                Info = new Info { MobiFlightType = mobiFlightType, FriendlyName = friendlyName, CanInstallFirmware = canInstallFirmware, LatestFirmwareVersion = latestFirmwareVersion }
            };
        }

        [TestMethod]
        public void CreateFirmwareOptions_ShouldOfferOnlyTheFirmwareItCanInstall()
        {
            // Arrange
            List<Board> boards =
            [
                CreateInstallableBoard("MobiFlight Mega", "Arduino Mega 2560"),
                CreateInstallableBoard("MobiFlight Uno", "Arduino Uno", canInstallFirmware: false),
                CreateInstallableBoard("MobiFlight Nano", "Arduino Nano", latestFirmwareVersion: null),
            ];

            // Act
            var options = ExecutionManager.CreateFirmwareOptions(boards);

            // Assert
            CollectionAssert.AreEqual(
                new List<FirmwareOption> { new() { MobiFlightType = "MobiFlight Mega", FriendlyName = "Arduino Mega 2560", Version = "3.1.4", PartnerLevel = BoardPartnerLevel.Core } },
                options);
        }

        [TestMethod]
        [DataRow(@"Community\kavSimulations", BoardPartnerLevel.Partner)]
        [DataRow(@"Community\MadMonkey", BoardPartnerLevel.Community)]
        public void CreateFirmwareOptions_ShouldOfferPartnerAndCommunityFirmware_WithItsProject(string basePath, BoardPartnerLevel partnerLevel)
        {
            // Arrange
            var board = CreateInstallableBoard("Kav Mega", "Kav Mega", basePath: basePath);
            board.Info.Community = new Community { Project = "KAV Simulations", Website = "https://jak-kav.co.uk/" };

            // Act
            var option = ExecutionManager.CreateFirmwareOptions([board]).Single();

            // Assert
            Assert.AreEqual(partnerLevel, option.PartnerLevel);
            Assert.AreSame(board.Info.Community, option.Community);
        }

        [TestMethod]
        [DataRow(@"Boards\mobiflight_mega.png", "/Boards/mobiflight_mega.png")]
        [DataRow(@"Community\CoreFlightTech\boards\coreflighttech_fcu_mega.png", "/Community/CoreFlightTech/boards/coreflighttech_fcu_mega.png")]
        [DataRow(null, null)]
        public void CreateFirmwareOptions_ShouldOfferTheBoardPictureAsUrl(string boardPicturePath, string imageUrl)
        {
            // Arrange
            var board = CreateInstallableBoard("MobiFlight Mega", "Arduino Mega 2560");
            board.Info.BoardPicturePath = boardPicturePath;

            // Act
            var option = ExecutionManager.CreateFirmwareOptions([board]).Single();

            // Assert
            Assert.AreEqual(imageUrl, option.ImageUrl);
        }

        [TestMethod]
        public void CreateFirmwareOptions_ShouldOfferThePredefinedDeviceConfigurations_OfTheBoardDefinition()
        {
            // Arrange
            var board = CreateInstallableBoard("MobiFlight Mega", "Arduino Mega 2560");
            board.Info.DeviceConfigs = [new DeviceConfigFile { Name = "Prototyping Board", Description = "The prototyping board from the shop", File = "prototyping-board.mega.mfmc" }];

            // Act
            var options = ExecutionManager.CreateFirmwareOptions([board]);

            // Assert
            Assert.AreSame(board.Info.DeviceConfigs, options.Single().DeviceConfigs);
        }

        [TestMethod]
        public void CreateFirmwareOptions_ShouldOfferWhetherTheFirmwareUsesABundledDeviceConfig()
        {
            // Arrange
            var board = CreateInstallableBoard("CoreFlightTech EFIS", "CoreFlightTech EFIS", basePath: @"Community\CoreFlightTech");
            board.Info.UsesBundledDeviceConfig = true;

            // Act
            var option = ExecutionManager.CreateFirmwareOptions([board]).Single();

            // Assert
            Assert.IsTrue(option.UsesBundledDeviceConfig);
        }

        [TestMethod]
        public async Task RunUpdateJobAsync_ShouldPublishThatTheJobFinished_WhenTheJobSucceeds()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RunUpdateJobAsync("SN-1", "Overhead Panel", [new FirmwareJobStep("UpdateFirmware", () => Task.FromResult(true))]);

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("SN-1", finished.Serial);
            Assert.AreEqual("SN-1", finished.ControllerSerial);
            Assert.AreEqual("UpdateFirmware", finished.Step);
        }

        [TestMethod]
        public async Task RunUpdateJobAsync_ShouldNotPublishThatTheJobFinished_WhenTheJobFails()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RunUpdateJobAsync("SN-1", "Overhead Panel", [new FirmwareJobStep("UpdateFirmware", () => Task.FromResult(false))]);

            // Assert
            Assert.IsEmpty(GetPublishedMessages<FirmwareJobFinished>());
            Assert.IsTrue(_executionManager.FirmwareJobs.GetJob("SN-1").Failed);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task RunDeviceConfigurationJobAsync_ShouldPublishThatTheJobFinished_OnlyWhenItSucceeds(bool succeeds)
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RunDeviceConfigurationJobAsync("SN-1", "Overhead Panel", [new FirmwareJobStep("UploadDeviceConfiguration", () => Task.FromResult(succeeds))]);

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().SingleOrDefault();
            Assert.AreEqual(succeeds ? "SN-1" : null, finished?.ControllerSerial);
            Assert.AreEqual(succeeds ? "UploadDeviceConfiguration" : null, finished?.Step);
            Assert.AreEqual(!succeeds, _executionManager.FirmwareJobs.GetJob("SN-1")?.Failed ?? false);
        }

        private static MobiFlightModule CreateModuleWithFirmware()
        {
            var board = new Board { Info = new Info { MobiFlightType = "MobiFlight Mega", FriendlyName = "Arduino Mega 2560" } };
            return new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Name = "Overhead Panel", Version = "3.1.4", Type = "MobiFlight Mega", Board = board });
        }

        [TestMethod]
        public void SaveDeviceConfiguration_ShouldSaveTheDevicesWithTheBoardTypeAndName_WhenTheFileCanBeWritten()
        {
            // Arrange
            var filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid()}.mfmc");
            var devices = new List<global::MobiFlight.Firmware.BaseDevice> { new global::MobiFlight.Firmware.Button { Name = "Battery master", Pin = "22" } };

            try
            {
                // Act
                ExecutionManager.SaveDeviceConfiguration(CreateModuleWithFirmware(), devices, filePath);

                // Assert
                var config = global::MobiFlight.Firmware.Config.LoadFromFile(filePath);
                Assert.AreEqual("MobiFlight Mega", config.ModuleType);
                Assert.AreEqual("Overhead Panel", config.ModuleName);
                Assert.AreEqual("Battery master", config.Items.Single().Name);
                var notification = GetPublishedMessages<Notification>().Single();
                Assert.AreEqual("DeviceConfigurationSaved", notification.Event);
                Assert.AreEqual(System.IO.Path.GetFileName(filePath), notification.Context["FileName"]);
            }
            finally
            {
                System.IO.File.Delete(filePath);
            }
        }

        [TestMethod]
        public void SaveDeviceConfiguration_ShouldPublishTheError_WhenTheFileCannotBeWritten()
        {
            // Arrange
            var filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString(), "overhead.mfmc");

            // Act
            ExecutionManager.SaveDeviceConfiguration(CreateModuleWithFirmware(), [], filePath);

            // Assert
            var notification = GetPublishedMessages<Notification>().Single();
            Assert.AreEqual("DeviceConfigurationSaveFailed", notification.Event);
            Assert.AreEqual("overhead.mfmc", notification.Context["FileName"]);
            Assert.IsFalse(string.IsNullOrEmpty(notification.Context["ErrorMessage"]));
        }

        [TestMethod]
        [DataRow("", "MobiFlight Mega", "MobiFlight Mega", DisplayName = "read from the board")]
        [DataRow("MobiFlight Uno", null, "MobiFlight Uno", DisplayName = "read from a file")]
        [DataRow("", null, "", DisplayName = "read from an old file")]
        public void CreateDeviceConfiguration_ShouldHaveTheBoardType_WhenItIsKnown(string configType, string moduleType, string expected)
        {
            // Arrange
            var config = new global::MobiFlight.Firmware.Config { ModuleType = configType };

            // Act
            var deviceConfiguration = ExecutionManager.CreateDeviceConfiguration(config, moduleType);

            // Assert
            Assert.AreEqual(expected, deviceConfiguration.ModuleType);
        }

        [TestMethod]
        public void OpenDeviceConfiguration_ShouldPublishTheDevicesOfTheFile_WhenTheFileCanBeRead()
        {
            // Arrange
            var filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid()}.mfmc");
            var driver = new global::MobiFlight.Firmware.MultiplexerDriver { PinSx = ["45", "46", "47", "48"] };
            var config = new global::MobiFlight.Firmware.Config { ModuleType = "MobiFlight Mega", ModuleName = "Overhead Panel" };
            config.Items.Add(driver);
            config.Items.Add(new global::MobiFlight.Firmware.InputMultiplexer(driver) { Name = "Switches", DataPin = "44" });

            try
            {
                config.SaveToFile(filePath);

                // Act
                _executionManager.OpenDeviceConfiguration("SN-1", filePath);

                // Assert
                var opened = GetPublishedMessages<DeviceConfigurationOpened>().Single();
                Assert.AreEqual("SN-1", opened.Serial);
                Assert.AreEqual("MobiFlight Mega", opened.DeviceConfiguration.ModuleType);
                // the driver isn't a device of its own
                var multiplexer = opened.DeviceConfiguration.Items.Single() as global::MobiFlight.Firmware.InputMultiplexer;
                Assert.AreEqual("Switches", multiplexer?.Name);
                CollectionAssert.AreEqual(driver.PinSx, multiplexer.Selector.PinSx);
            }
            finally
            {
                System.IO.File.Delete(filePath);
            }
        }

        [TestMethod]
        public void OpenDeviceConfiguration_ShouldPublishTheError_WhenTheFileCannotBeRead()
        {
            // Arrange
            var filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid()}.mfmc");

            try
            {
                System.IO.File.WriteAllText(filePath, "not a device configuration");

                // Act
                _executionManager.OpenDeviceConfiguration("SN-1", filePath);

                // Assert
                Assert.IsEmpty(GetPublishedMessages<DeviceConfigurationOpened>());
                var notification = GetPublishedMessages<Notification>().Single();
                Assert.AreEqual("DeviceConfigurationOpenFailed", notification.Event);
                Assert.AreEqual(System.IO.Path.GetFileName(filePath), notification.Context["FileName"]);
            }
            finally
            {
                System.IO.File.Delete(filePath);
            }
        }

        [TestMethod]
        public async Task RunInstallJobAsync_ShouldPublishTheNewSerial_WhenTheJobSucceeds()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = CreateBoard("Arduino Mega 2560") });
            var step = new FirmwareJobStep("InstallFirmware", () =>
            {
                // flashing gives the board its serial
                module.Serial = "SN-NEW";
                return Task.FromResult(true);
            });

            // Act
            await _executionManager.RunInstallJobAsync("PORT-COM5", module, [step]);

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("PORT-COM5", finished.Serial);
            Assert.AreEqual("SN-NEW", finished.ControllerSerial);
            Assert.AreEqual("InstallFirmware", finished.Step);
        }

        [TestMethod]
        public async Task RunInstallJobAsync_ShouldPublishTheLastStep_WhenTheJobUploadedADeviceConfiguration()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = CreateBoard("Arduino Mega 2560") });
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                module.Serial = "SN-NEW";
                return Task.FromResult(true);
            });
            var uploadDeviceConfiguration = new FirmwareJobStep("UploadDeviceConfiguration", () => Task.FromResult(true));

            // Act
            await _executionManager.RunInstallJobAsync("PORT-COM5", module, [installFirmware, uploadDeviceConfiguration]);

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("SN-NEW", finished.ControllerSerial);
            Assert.AreEqual("UploadDeviceConfiguration", finished.Step);
        }

        [TestMethod]
        public async Task RunInstallJobAsync_ShouldPublishTheInstall_WhenTheJobWaitedForTheBoardWithoutUploadingADeviceConfiguration()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "E:\\", Board = CreateBoard("Raspberry Pico") });
            var installFirmware = new FirmwareJobStep("InstallFirmware", () => Task.FromResult(true));
            var waitForControllerConnect = new FirmwareJobStep("WaitForControllerConnect", () =>
            {
                // the board came back with its serial
                module.Serial = "SN-NEW";
                return Task.FromResult(true);
            });

            // Act
            await _executionManager.RunInstallJobAsync("PORT-E:\\", module, [installFirmware, waitForControllerConnect]);

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("SN-NEW", finished.ControllerSerial);
            Assert.AreEqual("InstallFirmware", finished.Step);
        }

        [TestMethod]
        public async Task RunInstallJobAsync_ShouldNotPublishTheNewSerial_WhenTheJobFails()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = CreateBoard("Arduino Mega 2560") });

            // Act
            await _executionManager.RunInstallJobAsync("PORT-COM5", module, [new FirmwareJobStep("InstallFirmware", () => Task.FromResult(false))]);

            // Assert
            Assert.IsEmpty(GetPublishedMessages<FirmwareJobFinished>());
            Assert.IsTrue(_executionManager.FirmwareJobs.GetJob("PORT-COM5").Failed);
        }

        [TestMethod]
        public async Task RetryFirmwareJobAsync_ShouldPublishThatTheJobFinished_WhenTheFailedStepSucceedsOnTheNextTry()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = CreateBoard("Arduino Mega 2560") });
            var installFirmware = new FirmwareJobStep("InstallFirmware", () =>
            {
                module.Serial = "SN-NEW";
                return Task.FromResult(true);
            });
            var uploads = 0;
            var uploadDeviceConfiguration = new FirmwareJobStep("UploadDeviceConfiguration", () => Task.FromResult(++uploads > 1));
            await _executionManager.RunInstallJobAsync("PORT-COM5", module, [installFirmware, uploadDeviceConfiguration]);

            // Act
            await _executionManager.RetryFirmwareJobAsync("SN-NEW");

            // Assert
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("SN-NEW", finished.ControllerSerial);
            Assert.AreEqual("UploadDeviceConfiguration", finished.Step);
            Assert.IsNull(_executionManager.FirmwareJobs.GetJob("SN-NEW"));
        }

        [TestMethod]
        public async Task RunRemoveJobAsync_ShouldForgetTheController_WhenTheFirmwareIsRemoved()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, []);
            _executionManager.ControllerSettings = store;
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RunRemoveJobAsync("SN-1", "Overhead Panel", "COM5", [new FirmwareJobStep("RemoveFirmware", () => Task.FromResult(true))]);

            // Assert
            Assert.IsFalse(store.GetAll().ContainsKey("SN-1"));
            var controllers = GetPublishedMessages<ConnectedControllers>().Last().Controllers;
            Assert.IsEmpty(controllers.Where(c => c.Serial == "SN-1"));

            // the frontend follows the controller to the port it became
            var finished = GetPublishedMessages<FirmwareJobFinished>().Single();
            Assert.AreEqual("SN-1", finished.Serial);
            Assert.AreEqual("PORT-COM5", finished.ControllerSerial);
            Assert.AreEqual("RemoveFirmware", finished.Step);
        }

        [TestMethod]
        public async Task RunRemoveJobAsync_ShouldKeepTheController_WhenRemovingTheFirmwareFails()
        {
            // Arrange
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            store.RegisterDetectedController("SN-1", "Overhead Panel", ControllerType.MobiFlight, []);
            _executionManager.ControllerSettings = store;
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RunRemoveJobAsync("SN-1", "Overhead Panel", "COM5", [new FirmwareJobStep("RemoveFirmware", () => Task.FromResult(false))]);

            // Assert
            Assert.IsTrue(store.GetAll().ContainsKey("SN-1"));
            Assert.IsEmpty(GetPublishedMessages<FirmwareJobFinished>());
            Assert.IsTrue(_executionManager.FirmwareJobs.GetJob("SN-1").Failed);
        }

        [TestMethod]
        [DataRow(false, new[] { "RemoveFirmware", "ClearFirmwareInfo" }, DisplayName = "board that keeps its port")]
        [DataRow(true, new[] { "RemoveFirmware" }, DisplayName = "board that is reset for flashing")]
        public void CreateRemoveSteps_ShouldClearTheFirmwareInfoOnlyOnABoardThatKeepsItsPort(bool forceResetOnFirmwareUpdate, string[] expectedSteps)
        {
            // Arrange
            var board = CreateInstallableBoard("MobiFlight Mega", "Arduino Mega 2560");
            board.Connection = new Connection { ForceResetOnFirmwareUpdate = forceResetOnFirmwareUpdate };
            var module = new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = board });

            // Act
            var steps = _executionManager.CreateRemoveSteps(module);

            // Assert
            CollectionAssert.AreEqual(expectedSteps, steps.Select(step => step.Name).ToArray());
        }

        [TestMethod]
        public async Task RemoveFirmwareAsync_ShouldNotStartAJob_WhenTheControllerIsUnknown()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.RemoveFirmwareAsync("SN-UNKNOWN");

            // Assert
            Assert.IsNull(_executionManager.FirmwareJobs.GetJob("SN-UNKNOWN"));
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void CreateFirmware_ShouldOfferToRemoveTheFirmware_OnlyWhenTheBoardDefinitionAllowsIt(bool canResetBoard)
        {
            // Arrange
            var module = new MobiFlightModuleInfo
            {
                Version = "3.1.4",
                Board = new Board { Info = new Info { LatestFirmwareVersion = "3.1.4", CanResetBoard = canResetBoard } }
            };

            // Act
            var firmware = ExecutionManager.CreateFirmware(module);

            // Assert
            Assert.AreEqual(canResetBoard, firmware.CanResetBoard);
        }

        [TestMethod]
        public async Task InstallFirmwareAsync_ShouldNotStartAJob_WhenNoCompatibleBoardIsAtThePort()
        {
            // Arrange
            _executionManager.FirmwareJobs = new FirmwareJobRunner(null, null);

            // Act
            await _executionManager.InstallFirmwareAsync("PORT-COM9", "MobiFlight Mega", null);

            // Assert
            Assert.IsNull(_executionManager.FirmwareJobs.GetJob("PORT-COM9"));
            Assert.IsEmpty(GetPublishedMessages<FirmwareJobFinished>());
        }

        private static MobiFlightModule CreateModuleWithDeviceConfig()
        {
            var board = CreateInstallableBoard("MobiFlight Mega", "Arduino Mega 2560");
            board.Info.DeviceConfigs = [new DeviceConfigFile { Name = "Prototyping Board", File = "prototyping-board.mega.mfmc" }];
            return new MobiFlightModule(new MobiFlightModuleInfo { Port = "COM5", Board = board });
        }

        [TestMethod]
        public void CreateInstallSteps_ShouldNotUploadADeviceConfiguration_WhenTheUserBuildsTheirOwn()
        {
            // Act
            var steps = _executionManager.CreateInstallSteps(CreateModuleWithDeviceConfig(), null);

            // Assert
            CollectionAssert.AreEqual(new[] { "InstallFirmware", "ReconnectController" }, steps.Select(step => step.Name).ToArray());
        }

        [TestMethod]
        public void CreateInstallSteps_ShouldReconnectToTheBoardBeforeUploadingTheDeviceConfiguration_WhenItKeepsItsPort()
        {
            // Act
            var steps = _executionManager.CreateInstallSteps(CreateModuleWithDeviceConfig(), "prototyping-board.mega.mfmc");

            // Assert
            CollectionAssert.AreEqual(new[] { "InstallFirmware", "ReconnectController", "UploadDeviceConfiguration" }, steps.Select(step => step.Name).ToArray());
        }

        [TestMethod]
        [DataRow("E:\\", DisplayName = "board in bootloader mode")]
        [DataRow("COM5", DisplayName = "board that is reset for flashing")]
        public void CreateInstallSteps_ShouldWaitForTheBoardBeforeUploadingTheDeviceConfiguration_WhenItsPortGoesAwayWhileFlashing(string port)
        {
            // Arrange
            var module = CreateModuleWithDeviceConfig();
            var board = module.Board;
            board.Connection = new Connection { ForceResetOnFirmwareUpdate = true, TimeoutForFirmwareUpdate = 15000 };
            module = new MobiFlightModule(new MobiFlightModuleInfo { Port = port, Board = board });

            // Act
            var steps = _executionManager.CreateInstallSteps(module, "prototyping-board.mega.mfmc");

            // Assert
            CollectionAssert.AreEqual(new[] { "InstallFirmware", "WaitForControllerConnect", "UploadDeviceConfiguration" }, steps.Select(step => step.Name).ToArray());
        }

        [TestMethod]
        public void CreateInstallSteps_ShouldReturnNull_WhenTheBoardDefinitionDoesNotListTheDeviceConfiguration()
        {
            // Act
            var steps = _executionManager.CreateInstallSteps(CreateModuleWithDeviceConfig(), "unknown.mfmc");

            // Assert
            Assert.IsNull(steps);
        }

        [TestMethod]
        [DataRow("2.5.0", "3.1.4", true, true)]
        [DataRow("3.1.4", "3.1.4", true, false)]
        [DataRow("0.0.123", "3.1.4", true, false)]
        [DataRow("2.5.0", "3.1.4", false, false)]
        [DataRow("2.5.0", null, true, false)]
        public void CreateFirmware_ShouldOfferAnUpdate_OnlyWhenTheBoardCanBeUpdatedToANewerVersion(string current, string latest, bool canInstallFirmware, bool expectedUpdateAvailable)
        {
            // Arrange
            var module = new MobiFlightModuleInfo
            {
                Version = current,
                Board = new Board { Info = new Info { LatestFirmwareVersion = latest, CanInstallFirmware = canInstallFirmware } }
            };

            // Act
            var firmware = ExecutionManager.CreateFirmware(module);

            // Assert
            Assert.AreEqual(current, firmware.Current);
            Assert.AreEqual(latest, firmware.Latest);
            Assert.AreEqual(expectedUpdateAvailable, firmware.UpdateAvailable);
        }

        [TestMethod]
        public void CountFirmwareUpdates_ShouldCountOnlyTheBoardsWithAnUpdate()
        {
            // Arrange
            var board = new Board { Info = new Info { LatestFirmwareVersion = "3.1.4", CanInstallFirmware = true } };
            List<MobiFlightModuleInfo> modules =
            [
                new() { Version = "2.5.0", Board = board },
                new() { Version = "3.1.4", Board = board },
                new() { Version = "3.0.0", Board = board },
            ];

            // Act
            var count = ExecutionManager.CountFirmwareUpdates(modules);

            // Assert
            Assert.AreEqual(2, count);
        }

        [TestMethod]
        public void GetBoardsForFirmwareInstall_ShouldOfferOnlyEnabledBoardsWithoutFirmwareOnACOMPort()
        {
            // Arrange
            var board = new Board { Info = new Info { FriendlyName = "Arduino Mega 2560", CanInstallFirmware = true } };
            var newBoard = new MobiFlightModuleInfo { Port = "COM5", Board = board };
            List<MobiFlightModuleInfo> modules =
            [
                newBoard,
                new() { Port = "COM6", Board = board, Type = MobiFlightModule.TYPE_IGNORED },
                new() { Port = "COM7", Board = board, Type = MobiFlightModule.TYPE_BUSYPORT },
                new() { Port = "COM8", Board = board, Serial = "SN-1234567890", Version = "2.5.1" },
                new() { Port = "E:\\", Board = board },
                new() { Port = "COM9", Board = new Board { Info = new Info { FriendlyName = "Arduino Leonardo" } } },
            ];

            // Act
            var boards = ExecutionManager.GetBoardsForFirmwareInstall(modules);

            // Assert
            CollectionAssert.AreEqual(new List<MobiFlightModuleInfo> { newBoard }, boards);
        }

        #endregion
    }
}
