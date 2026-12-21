using MobiFlight.Controllers;
using System.Collections.Generic;

namespace MobiFlight
{
    [TestClass]
    public class MidiBoardManagerTests
    {
        private static (MidiBoardManager Manager, ControllerSettingsStore Store) CreateManager()
        {
            var json = "{}";
            var store = new ControllerSettingsStore(() => json, updated => json = updated);
            return (new MidiBoardManager(store), store);
        }

        #region TryExcludeMidiBoard

        [TestMethod]
        public void TryExcludeMidiBoard_ShouldExcludeBoard_WhenNameIsInLegacyExclusionList()
        {
            // Arrange
            var (manager, _) = CreateManager();
            var board = new MidiBoard(null, null, "X-TOUCH MINI", null);

            // Act
            var result = manager.TryExcludeMidiBoard(board, ["X-TOUCH MINI"]);

            // Assert
            Assert.IsTrue(result);
            Assert.Contains(board, manager.GetExcludedMidiBoards());
        }

        [TestMethod]
        public void TryExcludeMidiBoard_ShouldNotExcludeBoard_WhenNameIsNotInLegacyExclusionList()
        {
            // Arrange
            var (manager, _) = CreateManager();
            var board = new MidiBoard(null, null, "X-TOUCH MINI", null);

            // Act
            var result = manager.TryExcludeMidiBoard(board, ["MPD218"]);

            // Assert
            Assert.IsFalse(result);
            Assert.IsEmpty(manager.GetExcludedMidiBoards());
        }

        [TestMethod]
        public void TryExcludeMidiBoard_ShouldExcludeOnlyDisabledBoard_WhenTwoBoardsOfSameTypeAreConnected()
        {
            // Arrange
            var (manager, store) = CreateManager();
            var first = new MidiBoard(null, null, "X-TOUCH MINI", null);
            var second = new MidiBoard(null, null, "X-TOUCH MINI_2", null);
            store.RegisterDetectedController(second.Serial, second.Name, ControllerType.Midi, []);
            store.SetEnabled(second.Serial, false);

            // Act
            var firstExcluded = manager.TryExcludeMidiBoard(first, []);
            var secondExcluded = manager.TryExcludeMidiBoard(second, []);

            // Assert
            Assert.IsFalse(firstExcluded);
            Assert.IsTrue(secondExcluded);
            Assert.HasCount(1, manager.GetExcludedMidiBoards());
        }

        #endregion
    }
}
