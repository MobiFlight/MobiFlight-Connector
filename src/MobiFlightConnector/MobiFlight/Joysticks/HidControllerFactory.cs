using MobiFlight.Joysticks.Cdu;
using System;

namespace MobiFlight.Joysticks
{
    public class HidControllerFactory
    {
        public static bool CanCreate(string InstanceName)
        {
            if (String.IsNullOrWhiteSpace(InstanceName))
            {
                return false;
            }

            switch (InstanceName.Trim())
            {
                case "RMP Cube":
                case "EFIS Cube":
                case "FCU Cube":
                case "OVHD Cube":
                case "Logitech Switch Panel":
                case "Logitech Radio Panel":
                case "Logitech Multi Panel":
                case "MOZA MA3F MFCD Display":
                case "MOZA MB7F MFCD Display":
                case "MOZA MGX1000 Instrument Panel":
                    return true;
            }

            return false;
        }
        internal static Joystick Create(string serial, JoystickDefinition definition, ICduWebsocketHub hub)
        {
            Joystick result = null;
            switch (definition.InstanceName)
            {
                case "RMP Cube":
                    result = new WingFlex.RmpCube(definition);
                    break;
                case "EFIS Cube":
                    result = new WingFlex.EfisCube(definition);
                    break;
                case "FCU Cube":
                    result = new WingFlex.FcuCube(definition);
                    break;
                case "OVHD Cube":
                    result = new WingFlex.OvhdCube(definition);
                    break;
                case "Logitech Switch Panel":
                    result = new Logitech.SwitchPanel(definition);
                    break;
                case "Logitech Radio Panel":
                    result = new Logitech.RadioPanel(definition);
                    break;
                case "Logitech Multi Panel":
                    result = new Logitech.MultiPanel(definition);
                    break;
                case "MOZA MA3F MFCD Display":
                case "MOZA MB7F MFCD Display":
                    result = new Moza.MozaMcdu(serial, definition, hub);
                    break;
                case "MOZA MGX1000 Instrument Panel":
                    result = new Moza.MozaMxg1000(serial, definition);
                    break;
            }

            return result;
        }
    }
}