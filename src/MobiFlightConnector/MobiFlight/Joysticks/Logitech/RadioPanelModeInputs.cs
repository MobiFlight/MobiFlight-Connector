namespace MobiFlight.Joysticks.Logitech
{
    /// <summary>The per-row controls that are reported as mode-specific inputs.</summary>
    internal enum RadioPanelControl
    {
        InnerRight = 0,
        InnerLeft = 1,
        OuterRight = 2,
        OuterLeft = 3,
        ActStby = 4
    }

    /// <summary>
    /// Turns the physical Radio Panel buttons into the buttons MobiFlight raises: the two mode
    /// selectors as they are, and the encoders and ACT/STBY buttons as mode-specific buttons, e.g.
    /// "Encoder (COM1) - Inner - Right" is pressed while the inner encoder of a row turns right and
    /// that row's selector is on COM1. The mode buttons do not depend on the row, like the displays.
    /// </summary>
    internal sealed class RadioPanelModeInputs
    {
        public const int SelectorButtonCount = 14;
        public const int FirstButton = SelectorButtonCount;
        public const int ControlsPerMode = 5;
        public const int ButtonCount = RadioPanelModes.Count * ControlsPerMode;

        private const int RowCount = 2;

        // Physical button per row and control, see RadioPanelReport.
        private static readonly int[,] PhysicalButtons =
        {
            { 16, 17, 18, 19, 14 }, // upper: inner right, inner left, outer right, outer left, ACT/STBY
            { 20, 21, 22, 23, 15 }  // lower
        };

        // Mode each physical control was pressed in, so its release goes to the same mode button
        // even if the selector moved while the control was held.
        private readonly RadioPanelMode[,] PressedIn = new RadioPanelMode[RowCount, ControlsPerMode];

        public RadioPanelModeInputs()
        {
            for (var row = 0; row < RowCount; row++)
            {
                for (var control = 0; control < ControlsPerMode; control++)
                {
                    PressedIn[row, control] = RadioPanelMode.None;
                }
            }
        }

        /// <summary>
        /// COM1 and COM2 use the ids the top and bottom row controls had before the mode-specific
        /// inputs (14-23), so configs made for a top row on COM1 and a bottom row on COM2 keep
        /// working. The other modes follow from 24 on, five buttons each.
        /// </summary>
        public static int GetButtonIndex(RadioPanelMode mode, RadioPanelControl control)
        {
            if (mode is RadioPanelMode.Com1 or RadioPanelMode.Com2)
            {
                return PhysicalButtons[(int)mode, (int)control];
            }

            return FirstButton + ((int)mode * ControlsPerMode) + (int)control;
        }

        /// <summary>
        /// Creates the button state MobiFlight raises from the physical buttons in
        /// <paramref name="physical"/> and the current selector mode of each row.
        /// </summary>
        public JoystickState ToButtonState(JoystickState physical, RadioPanelMode upperMode, RadioPanelMode lowerMode)
        {
            var state = new JoystickState();
            for (var button = 0; button < SelectorButtonCount; button++)
            {
                state.Buttons[button] = physical.Buttons[button];
            }

            for (var row = 0; row < RowCount; row++)
            {
                var rowMode = row == 0 ? upperMode : lowerMode;

                for (var control = 0; control < ControlsPerMode; control++)
                {
                    if (!physical.Buttons[PhysicalButtons[row, control]])
                    {
                        PressedIn[row, control] = RadioPanelMode.None;
                        continue;
                    }

                    if (PressedIn[row, control] == RadioPanelMode.None)
                    {
                        PressedIn[row, control] = rowMode;
                    }

                    var mode = PressedIn[row, control];
                    if (mode == RadioPanelMode.None) continue;

                    state.Buttons[GetButtonIndex(mode, (RadioPanelControl)control)] = true;
                }
            }

            return state;
        }
    }
}
