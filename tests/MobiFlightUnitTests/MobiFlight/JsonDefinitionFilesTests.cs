using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.CustomDevices;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class JsonDefinitionFileTests
    {
        [TestInitialize]
        public void Setup() {
            // enable schema validation to not exceed 1,000 limit per hour
            // https://www.newtonsoft.com/jsonschema
            JsonBackedObject.SkipSchemaValidation = false;
        }

        [TestCleanup]
        public void Cleanup()
        {
            // enable schema validation
            // https://www.newtonsoft.com/jsonschema
            JsonBackedObject.SkipSchemaValidation = true;
        }

        [TestMethod()]
        public void BoardDefinitionFileTest()
        {
            BoardDefinitions.LoadDefinitions();

            Assert.IsFalse(BoardDefinitions.LoadingError);

            var coreBoard = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.AreEqual(BoardPartnerLevel.Core, coreBoard.PartnerLevel);

            var partnerBoard = BoardDefinitions.GetBoardByMobiFlightType("Kav Mega");
            Assert.AreEqual(BoardPartnerLevel.Partner, partnerBoard.PartnerLevel);

            var communityBoard = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight GenericI2C Mega");
            Assert.AreEqual(BoardPartnerLevel.Community, communityBoard.PartnerLevel);
        }

        [TestMethod()]
        public void BoardDefinitionFile_ShouldListTheDeviceConfigNamedAfterTheFirmware_WhenItListsNone()
        {
            BoardDefinitions.LoadDefinitions();

            var board = BoardDefinitions.GetBoardByMobiFlightType("CoreFlightTech FCU");

            Assert.AreEqual("coreflighttech_fcu_mega.mfmc", board.Info.DeviceConfigs.Single().File);
        }

        [TestMethod()]
        public void BoardDefinitionFile_ShouldListADeviceConfig_WhenItUsesABundledDeviceConfig()
        {
            BoardDefinitions.LoadDefinitions();

            foreach (var board in BoardDefinitions.Boards.Where(b => b.Info.UsesBundledDeviceConfig))
            {
                Assert.IsTrue(board.Info.DeviceConfigs?.Length > 0, board.Info.MobiFlightType);
            }
        }

        [TestMethod()]
        public void CustomDeviceDefinitionFileTest()
        {
            CustomDeviceDefinitions.LoadDefinitions();

            Assert.IsFalse(CustomDeviceDefinitions.LoadingError);
        }

        [TestMethod()]
        public void JoystickDefinitionFileTest()
        {
            var manager = new JoystickManager();

            Assert.IsFalse(manager.LoadingError);
        }

        [TestMethod()]
        public void MidiDefinitionFileTest()
        {
            var manager = new MidiBoardManager();

            Assert.IsFalse(manager.LoadingError);
        }

        [TestMethod()]
        [DataRow("VID_2341&PID_0001", "^VID_2341&PID_0001", true)]
        [DataRow("VID_2341&PID_0002", "^VID_2341&PID_0001", false)]
        [DataRow("VID_1A86&PID_7523", "^VID_1A86&PID_7523", true)]
        [DataRow("VID_0403+PID_6001+TEST", "^VID_0403\\+PID_6001\\+.+", true)]
        public void ByHardwareIdMatcher_IsMatchingCorrectly(string hardwareId, string hardwareIdPattern, bool expectedResult)
        {
            Assert.AreEqual(expectedResult, BoardDefinitions.ByHardwareIdMatcher(hardwareId, hardwareIdPattern));
        }
    }
}