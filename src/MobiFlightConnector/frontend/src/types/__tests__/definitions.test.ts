import { describe, it, expect } from "vitest"
import {
  calculateNamesAndLabelsForMidiController,
  JoystickDefinition,
  mapDeviceNameToLabel,
  MidiControllerDefinition,
} from "../definitions"

// Same shape as the backend payload: outputs have an Id and a Label but no Name
const joystick = {
  InstanceName: "Logitech Radio Panel",
  Inputs: [
    { Id: "24", Name: "Button 24", Label: "COM1 inner CW", Type: "Button" },
  ],
  Outputs: [
    {
      Id: "LCD COM1 ACTIVE",
      Label: "COM1 Active",
      Type: "LcdDisplay",
      Byte: 1,
      Bit: 0,
    },
  ],
} as unknown as JoystickDefinition

const midiDefinition: MidiControllerDefinition = {
  InstanceName: "Intech Studio: AC",
  EncoderNeutralPosition: 64,
  Inputs: [
    {
      Label: "Button %",
      LabelIds: ["1"],
      InputType: "Button",
      MessageType: "CC",
      MessageChannel: 1,
      MessageIds: [0],
    },
  ],
}

const mapLabel = (controllerName: string, deviceName: string) => {
  const midi = {
    ...midiDefinition,
    ProcessedLabels: calculateNamesAndLabelsForMidiController(midiDefinition),
  }
  return mapDeviceNameToLabel(controllerName, deviceName, [joystick], [midi])
}

describe("mapDeviceNameToLabel", () => {
  //#region Names with a label
  it.each([
    ["joystick input", "Logitech Radio Panel", "Button 24", "COM1 inner CW"],
    ["midi input", "Intech Studio: AC", "CC 1_0", "Button 1"],
  ])("returns the label of a %s", (_, controllerName, deviceName, expected) => {
    // Act
    const label = mapLabel(controllerName, deviceName)

    // Assert
    expect(label).toBe(expected)
  })
  //#endregion

  //#region Names without a label
  // Configs store the Id of a joystick LCD, which is not mapped to its label
  it.each([
    ["joystick LCD Id", "Logitech Radio Panel", "LCD COM1 ACTIVE"],
    ["unknown joystick input", "Logitech Radio Panel", "Button 99"],
    ["unknown midi input", "Intech Studio: AC", "CC 1_99"],
  ])("returns the name of a %s", (_, controllerName, deviceName) => {
    // Act
    const label = mapLabel(controllerName, deviceName)

    // Assert
    expect(label).toBe(deviceName)
  })

  it.each([
    ["ProtoBoard-v2", "LED 2"],
    ["", "Button 24"],
  ])(
    "returns the name if controller '%s' has no definition",
    (controllerName, deviceName) => {
      // Act
      const label = mapLabel(controllerName, deviceName)

      // Assert
      expect(label).toBe(deviceName)
    },
  )
  //#endregion
})
