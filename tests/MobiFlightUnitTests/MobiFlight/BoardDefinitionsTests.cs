using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight;

namespace MobiFlightUnitTests.MobiFlight
{
    [TestClass]
    public class BoardDefinitionsTests
    {
        [TestMethod]
        [DataRow("MobiFlight Mega", @"Boards\mobiflight_mega.png")]
        [DataRow("CoreFlightTech FCU", @"Community\CoreFlightTech\boards\coreflighttech_fcu_mega.png")]
        // the project's logo, because the board has no picture of its own
        [DataRow("Kav Mega", @"Community\kavSimulations\logo.png")]
        public void LoadDefinitions_ShouldKeepThePathOfTheBoardPicture(string mobiFlightType, string boardPicturePath)
        {
            // Act
            BoardDefinitions.LoadDefinitions();

            // Assert
            var board = BoardDefinitions.GetBoardByMobiFlightType(mobiFlightType);
            Assert.AreEqual(boardPicturePath, board.Info.BoardPicturePath);
        }
    }
}
