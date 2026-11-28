import { IConfigItem } from "@/types"
import {
  JoystickDefinition,
  mapDeviceNameToLabel,
  MidiControllerDefinition,
} from "@/types/definitions"
import { isEmpty } from "lodash-es"

/**
 * The value the "Names" filter uses for an item: the device label from the
 * controller definition (e.g. "COM1 inner CW" instead of "Button 24"), or "-" if
 * no device is set. It differs from the table cell in two cases:
 * - Items with only an input action are "-"; the cell shows "Input Action".
 * - Several devices ("AP|HDG") are one joined value; the cell shows the first one.
 */
export function getDeviceFilterLabel(
  item: IConfigItem,
  joystickDefinitions: JoystickDefinition[],
  midiControllerDefinitions: MidiControllerDefinition[],
): string {
  const deviceName = item.Device?.Name
  if (deviceName == null || isEmpty(deviceName)) return "-"

  return mapDeviceNameToLabel(
    item.Controller?.Name ?? "",
    deviceName,
    joystickDefinitions,
    midiControllerDefinitions,
  )
}
