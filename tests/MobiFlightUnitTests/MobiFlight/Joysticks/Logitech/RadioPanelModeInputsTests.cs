namespace MobiFlight.Joysticks.Logitech.Tests
{
    [TestClass]
    public class RadioPanelModeInputsTests
    {
        // Physical buttons, see RadioPanelReport.
        private const int UpperSelectorNav1 = 2;
        private const int LowerSelectorXpdr = 13;
        private const int UpperActStby = 14;
        private const int UpperInnerRight = 16;
        private const int UpperOuterLeft = 19;
        private const int LowerInnerRight = 20;

        private static readonly int[,] PhysicalButtons =
        {
            { 16, 17, 18, 19, 14 },
            { 20, 21, 22, 23, 15 }
        };

        private static JoystickState Physical(params int[] pressedButtons)
        {
            var state = new JoystickState();
            foreach (var button in pressedButtons)
            {
                state.Buttons[button] = true;
            }

            return state;
        }

        private static int[] PressedButtons(JoystickState state)
        {
            return Enumerable
                .Range(0, state.Buttons.Length)
                .Where(index => state.Buttons[index])
                .ToArray();
        }

        private static int ButtonIndex(RadioPanelMode mode, RadioPanelControl control) =>
            RadioPanelModeInputs.GetButtonIndex(mode, control);

        #region GetButtonIndex

        [TestMethod]
        public void GetButtonIndex_Com1AndCom2_UseIdsOfUpperAndLowerRowControls()
        {
            for (var control = 0; control < RadioPanelModeInputs.ControlsPerMode; control++)
            {
                Assert.AreEqual(PhysicalButtons[0, control], ButtonIndex(RadioPanelMode.Com1, (RadioPanelControl)control), $"COM1 control {control}");
                Assert.AreEqual(PhysicalButtons[1, control], ButtonIndex(RadioPanelMode.Com2, (RadioPanelControl)control), $"COM2 control {control}");
            }
        }

        [TestMethod]
        public void GetButtonIndex_OtherModes_FollowModeThenControlOrderFrom24()
        {
            Assert.AreEqual(24, ButtonIndex(RadioPanelMode.Nav1, RadioPanelControl.InnerRight));
            Assert.AreEqual(28, ButtonIndex(RadioPanelMode.Nav1, RadioPanelControl.ActStby));
            Assert.AreEqual(29, ButtonIndex(RadioPanelMode.Nav2, RadioPanelControl.InnerRight));
            Assert.AreEqual(48, ButtonIndex(RadioPanelMode.Xpdr, RadioPanelControl.ActStby));
        }

        [TestMethod]
        public void GetButtonIndex_EveryModeAndControl_HasItsOwnIndexAfterTheSelectors()
        {
            var indexes = RadioPanelModes.All
                .SelectMany(mode => Enumerable
                    .Range(0, RadioPanelModeInputs.ControlsPerMode)
                    .Select(control => ButtonIndex(mode, (RadioPanelControl)control)))
                .OrderBy(index => index)
                .ToArray();

            CollectionAssert.AreEqual(
                Enumerable.Range(RadioPanelModeInputs.FirstButton, RadioPanelModeInputs.ButtonCount).ToArray(),
                indexes);
        }

        #endregion

        #region ToButtonState

        [TestMethod]
        public void ToButtonState_KeepsSelectorButtons()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(UpperSelectorNav1, LowerSelectorXpdr), RadioPanelMode.Nav1, RadioPanelMode.Xpdr);

            // Assert
            CollectionAssert.AreEqual(new[] { UpperSelectorNav1, LowerSelectorXpdr }, PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_EncoderPulse_PressesOnlyButtonOfRowMode()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(UpperInnerRight), RadioPanelMode.Nav1, RadioPanelMode.Com1);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Nav1, RadioPanelControl.InnerRight) },
                PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_LowerRow_UsesLowerMode()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(LowerInnerRight), RadioPanelMode.Com1, RadioPanelMode.Xpdr);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Xpdr, RadioPanelControl.InnerRight) },
                PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_LowerRowOnCom1_PressesCom1Button()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(LowerInnerRight), RadioPanelMode.Nav1, RadioPanelMode.Com1);

            // Assert
            CollectionAssert.AreEqual(new[] { UpperInnerRight }, PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_BothRowsOnSameMode_ShareTheModeButton()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(UpperInnerRight, LowerInnerRight), RadioPanelMode.Com2, RadioPanelMode.Com2);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Com2, RadioPanelControl.InnerRight) },
                PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_ActStby_PressesModeActStby()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(UpperActStby), RadioPanelMode.Adf, RadioPanelMode.Com1);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Adf, RadioPanelControl.ActStby) },
                PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_SelectorMovedWhileHeld_StaysOnModeItWasPressedIn()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();
            inputs.ToButtonState(Physical(UpperActStby), RadioPanelMode.Com1, RadioPanelMode.Com1);

            // Act
            var stillHeld = inputs.ToButtonState(Physical(UpperActStby), RadioPanelMode.Com2, RadioPanelMode.Com1);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Com1, RadioPanelControl.ActStby) },
                PressedButtons(stillHeld));
        }

        [TestMethod]
        public void ToButtonState_ReleaseThenPressAfterSelectorMoved_UsesNewMode()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();
            inputs.ToButtonState(Physical(UpperInnerRight), RadioPanelMode.Com1, RadioPanelMode.Com1);
            var released = inputs.ToButtonState(Physical(), RadioPanelMode.Com2, RadioPanelMode.Com1);

            // Act
            var pressedAgain = inputs.ToButtonState(Physical(UpperInnerRight), RadioPanelMode.Com2, RadioPanelMode.Com1);

            // Assert
            Assert.IsEmpty(PressedButtons(released), "Release clears the mode button");
            CollectionAssert.AreEqual(
                new[] { ButtonIndex(RadioPanelMode.Com2, RadioPanelControl.InnerRight) },
                PressedButtons(pressedAgain));
        }

        [TestMethod]
        public void ToButtonState_UnknownRowMode_PressesNoButton()
        {
            // Arrange
            var inputs = new RadioPanelModeInputs();

            // Act
            var state = inputs.ToButtonState(Physical(UpperOuterLeft), RadioPanelMode.None, RadioPanelMode.Com1);

            // Assert
            Assert.IsEmpty(PressedButtons(state));
        }

        [TestMethod]
        public void ToButtonState_EveryRowModeAndControl_MapsToItsOwnButton()
        {
            for (var row = 0; row < 2; row++)
            {
                foreach (var mode in RadioPanelModes.All)
                {
                    for (var control = 0; control < RadioPanelModeInputs.ControlsPerMode; control++)
                    {
                        // Arrange
                        var inputs = new RadioPanelModeInputs();
                        var upper = row == 0 ? mode : RadioPanelMode.None;
                        var lower = row == 1 ? mode : RadioPanelMode.None;

                        // Act
                        var state = inputs.ToButtonState(Physical(PhysicalButtons[row, control]), upper, lower);

                        // Assert
                        var expected = ButtonIndex(mode, (RadioPanelControl)control);
                        CollectionAssert.AreEqual(new[] { expected }, PressedButtons(state), $"Row {row}, {mode}, control {control}");
                    }
                }
            }
        }

        #endregion

        #region Definition

        [TestMethod]
        public void Definition_InputIdsAreSequentialSoButtonIndexMatchesId()
        {
            // Arrange
            var definition = RadioPanelDefinition.Load();

            // Assert
            Assert.HasCount(RadioPanelModeInputs.FirstButton + RadioPanelModeInputs.ButtonCount, definition.Inputs);
            for (var index = 0; index < definition.Inputs.Count; index++)
            {
                Assert.AreEqual(index, definition.Inputs[index].Id, $"Input at position {index}");
                Assert.AreEqual(JoystickDeviceType.Button, definition.Inputs[index].Type, $"Input {index} type");
            }
        }

        [TestMethod]
        public void Definition_SelectorLabelsMatchTheirRowAndMode()
        {
            // Arrange
            var definition = RadioPanelDefinition.Load();
            var rows = new[] { "Top", "Bottom" };

            // Assert
            for (var row = 0; row < rows.Length; row++)
            {
                foreach (var mode in RadioPanelModes.All)
                {
                    var index = row * RadioPanelModes.Count + (int)mode;
                    var expected = $"Mode ({rows[row]}) - {RadioPanelModes.GetName(mode)}";
                    Assert.AreEqual(expected, definition.Inputs[index].Label, $"Input {index}");
                }
            }
        }

        [TestMethod]
        public void Definition_ModeInputLabelsMatchTheirModeAndControl()
        {
            // Arrange
            var definition = RadioPanelDefinition.Load();
            var controlLabels = new[]
            {
                "Encoder ({0}) - Inner - Right",
                "Encoder ({0}) - Inner - Left",
                "Encoder ({0}) - Outer - Right",
                "Encoder ({0}) - Outer - Left",
                "Button ({0}) - ACT/STBY"
            };

            // Assert
            foreach (var mode in RadioPanelModes.All)
            {
                for (var control = 0; control < RadioPanelModeInputs.ControlsPerMode; control++)
                {
                    var index = ButtonIndex(mode, (RadioPanelControl)control);
                    var expected = string.Format(controlLabels[control], RadioPanelModes.GetName(mode));
                    Assert.AreEqual(expected, definition.Inputs[index].Label, $"Input {index}");
                }
            }
        }

        #endregion
    }
}
