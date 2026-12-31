using MobiFlight.SimConnectMSFS;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass]
    public class DirectSimVarTests
    {
        #region Parse
        [TestMethod]
        [DataRow("(L:LIGHTING_CABIN_1)", "L:LIGHTING_CABIN_1", "number")]
        [DataRow("(L:LIGHTING_CABIN_1, Bool)", "L:LIGHTING_CABIN_1", "Bool")]
        [DataRow("(L:LIGHTING_CABIN_1,number)", "L:LIGHTING_CABIN_1", "number")]
        [DataRow("(L:Name With Spaces, enum)", "L:Name With Spaces", "enum")]
        [DataRow("(L:A32NX_ENGINE_N1:1)", "L:A32NX_ENGINE_N1:1", "number")]
        [DataRow("(L:A32NX_ENGINE_N1:1, Number)", "L:A32NX_ENGINE_N1:1", "Number")]
        [DataRow(" ( L:LIGHTING_CABIN_1 ) ", "L:LIGHTING_CABIN_1", "number")]
        [DataRow("(A:PLANE ALTITUDE, feet)", "PLANE ALTITUDE", "feet")]
        [DataRow("(A:NAV ACTIVE FREQUENCY:1, MHz)", "NAV ACTIVE FREQUENCY:1", "MHz")]
        [DataRow("(A:VERTICAL SPEED, feet/minute)", "VERTICAL SPEED", "feet/minute")]
        public void Parse_ShouldReturnNameAndUnit_WhenCodeIsPlainRead(string code, string name, string unit)
        {
            // Act
            var simVar = DirectSimVar.Parse(code);

            // Assert
            Assert.IsNotNull(simVar);
            Assert.AreEqual(name, simVar.Name);
            Assert.AreEqual(unit, simVar.Unit);
        }

        [TestMethod]
        [DataRow("", DisplayName = "Empty")]
        [DataRow("TestVar", DisplayName = "No RPN code")]
        [DataRow("(L:FOO) 100 *", DisplayName = "Calculation")]
        [DataRow("(L:FOO) (L:BAR) +", DisplayName = "Two reads")]
        [DataRow("1 (>L:FOO)", DisplayName = "Write")]
        [DataRow("(>L:FOO)", DisplayName = "Write without a value")]
        [DataRow("(E:LOCAL TIME, seconds)", DisplayName = "Other variable type")]
        [DataRow("(L:FOO, percent)", DisplayName = "L-var with a unit that needs a conversion")]
        [DataRow("(A:PLANE ALTITUDE)", DisplayName = "A-var without a unit")]
        [DataRow("(A:PLANE ALTITUDE, )", DisplayName = "A-var with a blank unit")]
        [DataRow("(L:FOO, )", DisplayName = "L-var with a blank unit")]
        [DataRow("(A: , feet)", DisplayName = "A-var with a blank name")]
        [DataRow("(L: )", DisplayName = "L-var with a blank name")]
        [DataRow("(A:TITLE, String)", DisplayName = "Text")]
        [DataRow("(A:TRANSPONDER CODE:1, BCO16)", DisplayName = "BCO value")]
        [DataRow("(A:COM ACTIVE FREQUENCY:1, Frequency BCD16)", DisplayName = "BCD value")]
        [DataRow("(A:CIRCUIT POWER SETTING:'Instrument_Lights'_n, Percent)", DisplayName = "Index with a name")]
        public void Parse_ShouldReturnNull_WhenWasmModuleMustRead(string code)
        {
            // Act
            var simVar = DirectSimVar.Parse(code);

            // Assert
            Assert.IsNull(simVar);
        }
        #endregion
    }
}
