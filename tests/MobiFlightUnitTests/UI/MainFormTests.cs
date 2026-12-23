using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.BrowserMessages.Incoming;
using MobiFlight.BrowserMessages.Outgoing;
using MobiFlight.Controllers;
using Moq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MobiFlight.UI.Tests
{
    [TestClass()]
    public class MainFormTests
    {
        private bool originalAutoRun;
        private StringCollection originalRecentFiles;
        private string _tempDirectory;
        private bool originalLoggingState;

        public class TestableMainForm : MainForm
        {
            public TestMessagePublisher Publisher { get; set; }
            public IMessagePublisher OriginalPublisher { get; private set; }
            protected override bool LogIsEnabled => false;

            public TestableMainForm()
            {
                // Creating the form installs a WinForms sync context on this unpumped test thread; drop it so async tests don't hang
                System.Threading.SynchronizationContext.SetSynchronizationContext(null);
            }

            // Skip capturing a UI SynchronizationContext and starting a real WebSocket server:
            // this constructor typically runs on a test worker thread with no message loop, so
            // capturing "the UI context" here would bind MessageExchange.Instance's global
            // fallback context to a thread that never pumps messages - silently breaking message
            // delivery for every later test that shares the singleton, regardless of test class.
            // SetTestPublisher()/RestorePublisher() below already provide test isolation for the
            // publisher itself.
            protected override void InitializeMessaging() { }

            // Expose protected/private members for testing if needed
            public new Dictionary<string, string> AutoLoadConfigs
            {
                get => base.AutoLoadConfigs;
                set => base.AutoLoadConfigs = value;
            }

            public new void UpdateAutoLoadMenu()
            {
                base.UpdateAutoLoadMenu();
            }

            public void InitializeExecutionManager()
            {
                var methodInfo = typeof(MainForm).GetMethod("InitializeExecutionManager", BindingFlags.NonPublic | BindingFlags.Instance);
                methodInfo.Invoke(this, new object[] { });
            }

            public async Task InitializeProjectListManagerAsync()
            {
                var propertyInfo = typeof(MainForm).GetProperty("ProjectListManager", BindingFlags.NonPublic | BindingFlags.Instance);
                var projectListManager = new ProjectListManager();

                await projectListManager.InitializeFromSettingsAsync(new ControllerBindingService(ExecutionManager)).ConfigureAwait(false);
                propertyInfo.SetValue(this, projectListManager);
            }

            internal void InitializeControllerBindingService(ControllerBindingService service = null)
            {
                ControllerBindingService = service ?? new ControllerBindingService(ExecutionManager);
            }

            // Expose method to simulate the ExecutionManager event
            public void SimulateConfigChanged(IConfigItem configItem)
            {
                var method = typeof(MainForm).GetMethod("OnConfigItemHasChanged",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                method.Invoke(this, new object[] { configItem, EventArgs.Empty });
            }

            public void SetTestPublisher()
            {
                OriginalPublisher = MessageExchange.Instance.GetPublisher();
                Publisher = new TestMessagePublisher();
                MessageExchange.Instance.SetPublisher(Publisher);
            }

            public void RestorePublisher()
            {
                MessageExchange.Instance.SetPublisher(OriginalPublisher);
            }

            protected override void SetVisibleCore(bool value)
            {
                base.SetVisibleCore(false);
            }
        }

        private TestableMainForm _mainForm;

        [TestInitialize]
        public void SetUp()
        {
            // Ensure no subscriptions or UI context leak from previous tests.
            MessageExchange.Instance.ClearSubscriptions();
            MessageExchange.Instance.SetSynchronizationContext(null);

            // Initialize the MainForm
            _mainForm = new TestableMainForm();

            // Save original RecentFiles
            originalRecentFiles = Properties.Settings.Default.RecentFiles;

            // Save original AutoRun setting
            originalAutoRun = Properties.Settings.Default.AutoRun;

            // Initialize with clean state
            Properties.Settings.Default.RecentFiles = new StringCollection();

            // Create a temporary test directory
            _tempDirectory = Path.Combine(Path.GetTempPath(), "MainFormTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_tempDirectory);

            _mainForm.SetTestPublisher();

            // disable logging
            originalLoggingState = Log.Instance.Enabled;
            Log.Instance.Enabled = false;
        }

        [TestCleanup]
        public void Cleanup()
        {
            // Restore original RecentFiles
            Properties.Settings.Default.RecentFiles = originalRecentFiles;
            Properties.Settings.Default.AutoRun = originalAutoRun;
            Properties.Settings.Default.Save();

            _mainForm.RestorePublisher();

            // Isolate the next test from subscriptions created by this MainForm
            // and its ExecutionManager.
            MessageExchange.Instance.ClearSubscriptions();
            MessageExchange.Instance.SetSynchronizationContext(null);

            try
            {
                // Clean up test directory
                if (Directory.Exists(_tempDirectory))
                {
                    Directory.Delete(_tempDirectory, true);
                }
            }
            catch { }
            finally
            {
                // Restore logging state
                Log.Instance.Enabled = originalLoggingState;
            }
        }

        /// <summary>
        /// Helper method to create a temporary test file
        /// </summary>
        private string CreateTestFile(string fileName)
        {
            var filePath = Path.Combine(_tempDirectory, fileName);
            var testProject = new Project() { FilePath = filePath };
            testProject.SaveFile();
            return filePath;
        }

        [TestMethod()]
        public void CreateNewProject_ProjectHasUnsavedChanges_Updates_Correctly()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            Assert.IsFalse(_mainForm.ProjectHasUnsavedChanges, "ProjectHasUnsavedChanges should be False when initializing MainForm.");

            _mainForm.CreateNewProject(new Project());
            Assert.IsTrue(_mainForm.ProjectHasUnsavedChanges, "ProjectHasUnsavedChanges should be True when creating a new project.");

            // save it to bring it into clean state
            var tempFilePath = Path.Combine(Path.GetTempPath(), $"test_project_{Guid.NewGuid()}.mfproj");
            try
            {
                var saveMethod = typeof(MainForm).GetMethod("SaveConfig", BindingFlags.NonPublic | BindingFlags.Instance);
                saveMethod.Invoke(_mainForm, new object[] { tempFilePath });
                Assert.IsFalse(_mainForm.ProjectHasUnsavedChanges, "ProjectHasUnsavedChanges should be false when the project has been saved.");
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    // This sometimes fails in CI environments due to file locks.
                    // Just continue because Delete is not critical for the test.
                    try { File.Delete(tempFilePath); } catch { }
                }
            }

            // Act
            _mainForm.CreateNewProject(new Project());

            // Assert
            Assert.IsTrue(_mainForm.ProjectHasUnsavedChanges, "ProjectHasUnsavedChanges should be true when starting with a fresh project.");
        }

        [TestMethod()]
        public void AddNewFileToProjectTest_ProjectHasUnsavedChanges_Updates_Correctly()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();

            Assert.IsFalse(
                _mainForm.ProjectHasUnsavedChanges
            );

            var revisionField = typeof(MainForm).GetField(
                "_projectChangeRevision",
                BindingFlags.NonPublic | BindingFlags.Instance
            );

            Assert.IsNotNull(revisionField);

            long revisionBefore =
                (long)revisionField.GetValue(_mainForm);

            // Act
            _mainForm.AddNewFileToProject("New profile");

            // Assert
            Assert.IsTrue(
                _mainForm.ProjectHasUnsavedChanges,
                "Adding a profile should mark the project as dirty."
            );

            long revisionAfter = (long)revisionField.GetValue(_mainForm);

            Assert.AreEqual(
                revisionBefore + 1,
                revisionAfter,
                "Adding a profile should generate exactly one project change."
            );
        }

        [TestMethod()]
        public void UpdateAutoLoadMenu_Doesnt_Throw_Exception()
        {
            // Arrange
            var exceptionThrown = false;
            try
            {
                _mainForm.UpdateAutoLoadMenu();
            }
            catch
            {
                exceptionThrown = true;
            }

            // Act & Assert
            Assert.IsFalse(exceptionThrown, "UpdateAutoLoadMenu should not throw an exception.");

            // Arrange
            _mainForm.AutoLoadConfigs = new Dictionary<string, string>
            {
                { "NONE:No aircraft detected", "Path/To/TestConfig1" },
            };

            try
            {
                // Act
                _mainForm.UpdateAutoLoadMenu();
            }
            catch
            {
                exceptionThrown = true;
            }

            // Act & Assert
            Assert.IsFalse(exceptionThrown, "UpdateAutoLoadMenu should not throw an exception.");
        }

        [TestMethod()]
        public async Task RecentFilesRemove_ViaCommandMainMenu_ShouldRemoveFromBothLists()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            await _mainForm.InitializeProjectListManagerAsync().ConfigureAwait(false);

            var recentFilesCollection = new StringCollection
            {
                CreateTestFile("project1.mfproj"),
                CreateTestFile("project2.mfproj"),
                CreateTestFile("project3.mfproj")
            };

            var testFiles = new String[recentFilesCollection.Count];
            recentFilesCollection.CopyTo(testFiles, 0);

            Properties.Settings.Default.RecentFiles = recentFilesCollection;
            Properties.Settings.Default.Save();

            // Re-initialize after adding files
            await _mainForm.InitializeProjectListManagerAsync().ConfigureAwait(false);

            // Create the command message
            var command = new CommandMainMenu
            {
                Action = CommandMainMenuAction.virtual_recent_remove,
                Index = 1  // Remove the middle entry (project2)
            };

            // Get the handler
            var handler = new MobiFlight.BrowserMessages.Incoming.Handler.CommandMainMenuHandler(_mainForm);

            // Act
            handler.Handle(command);

            // Assert - RecentFiles updated
            var recentFiles = Properties.Settings.Default.RecentFiles;
            Assert.HasCount(2, recentFiles, "Should have 2 files remaining in RecentFiles");
            Assert.AreEqual(testFiles[0], recentFiles[0]);
            Assert.AreEqual(testFiles[2], recentFiles[1]);
            Assert.DoesNotContain(testFiles[1], recentFiles, "Removed file should not be in RecentFiles");

            // Assert - ProjectList also updated
            var propertyInfo = typeof(MainForm).GetProperty("ProjectListManager", BindingFlags.NonPublic | BindingFlags.Instance);
            var projectListManager = propertyInfo.GetValue(_mainForm) as ProjectListManager;
            var projectFiles = projectListManager.GetProjects();

            Assert.HasCount(2, projectFiles, "Should have 2 files remaining in ProjectList");
            Assert.AreEqual(testFiles[0], projectFiles[0].FilePath);
            Assert.AreEqual(testFiles[2], projectFiles[1].FilePath);
            Assert.DoesNotContain(testFiles[1], projectFiles, "Removed file should not be in ProjectList");
        }

        #region Update window title tests
        [TestMethod()]
        public void SetProjectFilePathInTitle_WithSavedProject_ShowsCorrectFilePath()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            var testProjectName = "MyTestProject";
            var tempFilePath = Path.Combine(_tempDirectory, $"{testProjectName}.mfproj");

            var project = new Project() { Name = testProjectName };

            _mainForm.CreateNewProject(project);

            // Act - Save the project to establish a file path
            var saveMethod = typeof(MainForm).GetMethod("SaveConfig", BindingFlags.NonPublic | BindingFlags.Instance);
            saveMethod.Invoke(_mainForm, new object[] { tempFilePath });

            // Assert - Title should show file path without asterisk (saved state)
            var expectedTitle = $"{tempFilePath} - MobiFlight Connector - {MainForm.DisplayVersion()}";
            Assert.AreEqual(expectedTitle, _mainForm.Text, "Title should display project file path without unsaved indicator");
            Assert.IsFalse(_mainForm.ProjectHasUnsavedChanges, "Project should not have unsaved changes");
        }

        [TestMethod()]
        public void SetProjectFilePathInTitle_WithUnsavedChanges_ShowsAsterisk()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            var testProjectName = "MyTestProject";
            var tempFilePath = Path.Combine(_tempDirectory, $"{testProjectName}.mfproj");

            // Act - Create a new project (unsaved state)
            var project = new Project() { Name = testProjectName };
            _mainForm.CreateNewProject(project);

            // Assert - Title should show file path WITH asterisk (unsaved state)
            var expectedTitle = $"* - MobiFlight Connector - {MainForm.DisplayVersion()}";
            Assert.AreEqual(expectedTitle, _mainForm.Text, "Title should display at least unsaved indicator (*)");

            // Arrange - Save first to establish file path
            var saveMethod = typeof(MainForm).GetMethod("SaveConfig", BindingFlags.NonPublic | BindingFlags.Instance);
            saveMethod.Invoke(_mainForm, new object[] { tempFilePath });

            // Act - Make a change to trigger unsaved state
            _mainForm.AddNewFileToProject("New profile");

            // Assert - Title should show file path WITH asterisk (unsaved state)
            expectedTitle = $"{tempFilePath}* - MobiFlight Connector - {MainForm.DisplayVersion()}";
            Assert.AreEqual(expectedTitle, _mainForm.Text, "Title should display project file path with unsaved indicator");
            Assert.IsTrue(_mainForm.ProjectHasUnsavedChanges, "Project should have unsaved changes");
        }

        [TestMethod()]
        public void SetProjectFilePathInTitle_WithNoProject_ShowsOnlyVersionInfo()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();

            // Act - Call SetTitle with empty string (simulates no project loaded)
            var setTitleMethod = typeof(MainForm).GetMethod("SetTitle", BindingFlags.NonPublic | BindingFlags.Instance);
            setTitleMethod.Invoke(_mainForm, new object[] { "" });

            // Assert - Title should show only version info
            var expectedTitle = $"MobiFlight Connector - {MainForm.DisplayVersion()}";
            Assert.AreEqual(expectedTitle, _mainForm.Text, "Title should display only version info when no project is loaded");
        }
        #endregion

        #region GetFirstExistingRecentFileOrNull tests

        [TestMethod()]
        public void GetFirstExistingRecentFileOrNull_EmptyRecentFiles_ReturnsNull()
        {
            // Arrange
            Properties.Settings.Default.RecentFiles = new StringCollection();

            // Act
            var result = _mainForm.GetFirstExistingRecentFileOrNull();

            // Assert
            Assert.IsNull(result, "Should return null when RecentFiles is empty");
        }

        [TestMethod()]
        public void GetFirstExistingRecentFileOrNull_NoExistingFiles_ReturnsNull()
        {
            // Arrange
            Properties.Settings.Default.RecentFiles =
                new StringCollection
                {
                    Path.Combine(_tempDirectory, "nonexistent1.mfproj"),
                    Path.Combine(_tempDirectory, "nonexistent2.mfproj")
                };

            // Act
            var result = _mainForm.GetFirstExistingRecentFileOrNull();

            // Assert
            Assert.IsNull(result, "Should return null when no files exist");
        }

        [TestMethod()]
        public void GetFirstExistingRecentFileOrNull_WithExistingFile_ReturnsFirstExisting()
        {
            // Arrange
            var nonExistentFile = Path.Combine(_tempDirectory, "nonexistent.mfproj");
            var existingFile = CreateTestFile("existing.mfproj");

            Properties.Settings.Default.RecentFiles =
                new StringCollection
                {
                    nonExistentFile,
                    existingFile
                };

            // Act
            var result = _mainForm.GetFirstExistingRecentFileOrNull();

            // Assert
            Assert.AreEqual(existingFile, result, "Should return the first existing file");
        }

        [TestMethod()]
        public void GetFirstExistingRecentFileOrNull_NullRecentFiles_ReturnsNull()
        {
            // Arrange
            Properties.Settings.Default.RecentFiles = null;

            // Act
            var result = _mainForm.GetFirstExistingRecentFileOrNull();

            // Assert
            Assert.IsNull(result, "Should return null when RecentFiles is null");
        }

        #endregion

        #region Classic controller settings
        [TestMethod]
        [DataRow("PORT-COM3", "COM3")]
        [DataRow("SN-NOT-CONNECTED", null)]
        [DataRow("JS-1", null)]
        [DataRow(null, null)]
        public void FindControllerForSettingsDialog_ShouldSelectTheControllerByItsPort_WhenItCanBeFound(string serial, string expectedPort)
        {
            // Arrange
            _mainForm.InitializeExecutionManager();

            // Act
            var controller = _mainForm.FindControllerForSettingsDialog(serial);

            // Assert
            Assert.AreEqual(expectedPort, controller?.Port);
        }
        #endregion

        #region Controller Binding Updates when config changes
        [TestMethod]
        public void ControllerBindings_UpdateWhenConfigChanges()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            _mainForm.InitializeControllerBindingService();

            var executionManager = _mainForm.ExecutionManager;
            var initialConfigItem = new OutputConfigItem
            {
                Name = "Initial Item",
                Controller = new Controller() { Name = "Initial Controller", Serial = "SN-1111" }
            };

            executionManager.Project.ConfigFiles.Add(new ConfigFile() { Label = "ControllerBindings_UpdateWhenConfigChanges" });
            executionManager.Project.ConfigFiles[0].ConfigItems.Add(initialConfigItem);

            _mainForm.SimulateConfigChanged(initialConfigItem);
            // we triggered a publish, so let's reset it
            // to track only the next one for this test
            _mainForm.Publisher.Reset();

            var controllerBindings = executionManager.Project.ControllerBindings;

            Assert.HasCount(1, controllerBindings);
            Assert.AreEqual("Initial Controller", controllerBindings[0].OriginalController.Name, "Initial controller name should match");
            Assert.AreEqual("SN-1111", controllerBindings[0].OriginalController.Serial, "Initial controller serial should match");

            var updatedConfigItem = new OutputConfigItem
            {
                Name = "Updated Item",
                Controller = new Controller() { Name = "Updated Controller", Serial = "SN-2222" }
            };

            executionManager.Project.ConfigFiles[0].ConfigItems[0] = updatedConfigItem;
            _mainForm.SimulateConfigChanged(initialConfigItem);

            var updateControllerBindings = executionManager.Project.ControllerBindings;

            // Assert - Message WAS published
            var publishedBindingUpdates = _mainForm.Publisher.PublishedMessages.FirstOrDefault() as ControllerBindingsUpdate;

            // Assert - No binding update message published
            Assert.IsNotNull(publishedBindingUpdates, "There should be a published message");
            Assert.HasCount(publishedBindingUpdates.Bindings.Count, updateControllerBindings, "Number of bindings in message should match current bindings");

            Assert.AreEqual("Updated Controller", updateControllerBindings[0].OriginalController.Name, "Updated controller name should match");
            Assert.AreEqual("SN-2222", updateControllerBindings[0].OriginalController.Serial, "Updated controller serial should match");
        }

        [TestMethod]
        public void ConfigItemModified_BindingsUnchanged_DoesNotPublishUpdate()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            _mainForm.InitializeControllerBindingService();
            var executionManager = _mainForm.ExecutionManager;

            var initialConfigItem = new OutputConfigItem
            {
                Name = "Initial Item",
                Controller = new Controller() { Name = "Initial Controller", Serial = "SN-1111" }
            };

            executionManager.Project.ConfigFiles.Add(new ConfigFile() { Label = "ControllerBindings_UpdateWhenConfigChanges" });
            executionManager.Project.ConfigFiles[0].ConfigItems.Add(initialConfigItem);

            _mainForm.SimulateConfigChanged(initialConfigItem);
            // we triggered a publish, so let's reset it
            // to track only the next one for this test
            _mainForm.Publisher.Reset();

            // Act - Modify a non-controller property (doesn't affect bindings)
            initialConfigItem.Active = false;
            _mainForm.SimulateConfigChanged(initialConfigItem);

            // Assert - Message WAS published
            var publishedBindingUpdates = _mainForm.Publisher.PublishedMessages.FirstOrDefault() as ControllerBindingsUpdate;

            // Assert - No binding update message published
            Assert.IsNull(publishedBindingUpdates, "Should NOT publish ControllerBindingsUpdate when bindings haven't changed");
        }
        #endregion

        #region Browser Message Handling Tests
        [TestMethod]
        public void ToggleAutoRun_PublishesSettingsUpdate()
        {
            // Arrange
            var initialAutoRun = Properties.Settings.Default.AutoRun;

            // Act (Simulate Frontend action after clicking on autorun toggle button)
            var jsonMessage = JsonConvert.SerializeObject(new BrowserMessages.Message<CommandProjectToolbar>(new CommandProjectToolbar()
            {
                Action = CommandProjectToolbarAction.toggleAutoRun
            }));

            _mainForm.Publisher.SimulateIncomingMessage(jsonMessage);

            // Assert
            var settingsMessage = _mainForm.Publisher.PublishedMessages.FirstOrDefault(m => m.GetType() == typeof(Settings)) as Settings;
            Assert.IsNotNull(settingsMessage, "Settings message should be published");
            Assert.AreEqual(!initialAutoRun, settingsMessage.AutoRun,
                "AutoRun should be toggled in published settings");
        }

        [TestMethod]
        public void CommandAddConfigItem_CreatesOutputConfigItemWithoutSourceSet()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();
            _mainForm.InitializeControllerBindingService();
            var executionManager = _mainForm.ExecutionManager;
            
            var configFile = new ConfigFile() { Label = "TestConfigFile" };
            executionManager.Project.Sim = "msfs";
            executionManager.Project.ConfigFiles.Add(configFile);
            
            // Act - Simulate Frontend action to add config item
            var jsonMessage = JsonConvert.SerializeObject(new BrowserMessages.Message<CommandAddConfigItem>(new CommandAddConfigItem()));

            _mainForm.Publisher.SimulateIncomingMessage(jsonMessage);
            
            // Assert - The new config item should be added to the project's config file
            Assert.HasCount(1, configFile.ConfigItems, "There should be one config item in the config file");
            Assert.IsInstanceOfType<OutputConfigItem>(configFile.ConfigItems[0], "Config should be an OutputConfigItem");
            Assert.IsNull((configFile.ConfigItems[0] as OutputConfigItem).Source, "The Source of the new config item should be null");
        }
        #endregion

        [TestMethod]
        public void UndoAddedProfile_RestoresCleanProjectState()
        {
            // Arrange
            _mainForm.InitializeExecutionManager();

            var project = new Project();
            _mainForm.CreateNewProject(project);

            var filePath = Path.Combine(_tempDirectory, "UndoCleanState.mfproj");

            // Save the project to establish a clean baseline.
            var saveMethod = typeof(MainForm).GetMethod(
                "SaveConfig",
                BindingFlags.NonPublic | BindingFlags.Instance
            );

            Assert.IsNotNull(saveMethod);

            saveMethod.Invoke(_mainForm, new object[] { filePath });

            Assert.IsFalse(_mainForm.ProjectHasUnsavedChanges);

            int originalProfileCount =
                _mainForm.ExecutionManager.Project.ConfigFiles.Count;

            // Act: Add a new profile.
            _mainForm.AddNewFileToProject("Test Profile");

            Assert.IsTrue(_mainForm.ProjectHasUnsavedChanges);

            Assert.HasCount(
                originalProfileCount + 1,
                _mainForm.ExecutionManager.Project.ConfigFiles);

            // Simulate the frontend requesting Undo.
            var undoMessage = JsonConvert.SerializeObject(
                new Message<object>(
                    "CommandUndoConfigList",
                    new CommandUndoConfigList { Steps = 1 }
                )
            );

            _mainForm.Publisher.SimulateIncomingMessage(undoMessage);

            // Assert: The profile is removed.
            Assert.HasCount(
                originalProfileCount,
                _mainForm.ExecutionManager.Project.ConfigFiles);

            // The project must no longer be dirty.
            Assert.IsFalse(
                _mainForm.ProjectHasUnsavedChanges,
                "Undoing all changes should restore the clean project state."
            );

            // The unsaved-changes asterisk must disappear.
            Assert.DoesNotContain(
                _mainForm.Text,
                filePath + "*"
            );
        }

        #region Merge an existing project

        // Issue 3592: Selects the second of two profiles and returns the path of a project to merge.
        private string ArrangeMerge(ControllerBindingService service = null)
        {
            _mainForm.InitializeExecutionManager();
            _mainForm.InitializeControllerBindingService(service);

            var project = new Project();
            project.ConfigFiles.Add(new ConfigFile { Label = "First" });
            project.ConfigFiles.Add(new ConfigFile { Label = "Second" });
            _mainForm.ExecutionManager.Project = project;
            _mainForm.ExecutionManager.ActiveConfigIndex = 1;

            var filePath = Path.Combine(_tempDirectory, "Merge.mfproj");
            var projectToMerge = new Project { FilePath = filePath };
            projectToMerge.ConfigFiles.Add(new ConfigFile { Label = "Merged 1", EmbedContent = true });
            projectToMerge.ConfigFiles.Add(new ConfigFile { Label = "Merged 2", EmbedContent = true });
            projectToMerge.SaveFile();

            _mainForm.Publisher.Reset();
            return filePath;
        }

        [TestMethod]
        public void LoadConfig_ShouldPublishFirstMergedIndexAfterProject_WhenMergeSucceeds()
        {
            // Arrange
            var filePath = ArrangeMerge();

            // Act
            _mainForm.LoadConfig(filePath, true);

            // Assert
            var messages = _mainForm.Publisher.PublishedMessages;
            var profilesMerged = messages.OfType<ProfilesMerged>().Single();
            var firstMergedProfile = _mainForm.ExecutionManager.Project.ConfigFiles[profilesMerged.FirstIndex];

            Assert.HasCount(4, _mainForm.ExecutionManager.Project.ConfigFiles);
            Assert.AreEqual("Merged 1", firstMergedProfile.Label);
            Assert.IsGreaterThan(messages.FindLastIndex(m => m is Project), messages.IndexOf(profilesMerged));
        }

        [TestMethod]
        public void LoadConfig_ShouldKeepActiveProfile_WhenMergeIsRolledBack()
        {
            // Arrange
            var failingService = new Mock<ControllerBindingService>(null);
            failingService.Setup(s => s.PerformAutoBinding(It.IsAny<Project>())).Throws(new InvalidOperationException("Test"));
            var filePath = ArrangeMerge(failingService.Object);

            // Act
            _mainForm.LoadConfig(filePath, true);

            // Assert
            Assert.HasCount(2, _mainForm.ExecutionManager.Project.ConfigFiles);
            Assert.AreEqual(1, _mainForm.ExecutionManager.ActiveConfigIndex);
            Assert.IsEmpty(_mainForm.Publisher.PublishedMessages.OfType<ProfilesMerged>());
        }

        [TestMethod]
        public void LoadConfig_ShouldNotPublishProfilesMerged_WhenProjectIsOpened()
        {
            // Arrange
            var filePath = ArrangeMerge();

            // Act
            _mainForm.LoadConfig(filePath);

            // Assert
            Assert.HasCount(2, _mainForm.ExecutionManager.Project.ConfigFiles);
            Assert.IsEmpty(_mainForm.Publisher.PublishedMessages.OfType<ProfilesMerged>());
        }

        #endregion

        public class TestMessagePublisher : IMessagePublisher
        {
            public List<object> PublishedMessages { get; } = new List<object>();
            private Action<object> _onMessageReceived;

            public void Publish<TEvent>(TEvent eventToPublish)
            {
                PublishedMessages.Add(eventToPublish);
            }

            public void OnMessageReceived(Action<string> callback)
            {
                _onMessageReceived = (message) => callback((string)message);
            }

            public void Reset()
            {
                PublishedMessages.Clear();
            }

            public void SimulateIncomingMessage(string jsonMessage)
            {
                // Force inline dispatch - this test's MainForm never calls SetSynchronizationContext,
                // but the singleton could carry a leftover context from another test class.
                MessageExchange.Instance.SetSynchronizationContext(null);
                _onMessageReceived?.Invoke(jsonMessage);
            }
        }
    }
}