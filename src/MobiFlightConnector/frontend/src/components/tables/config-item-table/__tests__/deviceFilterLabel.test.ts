import { describe, it, expect } from "vitest"
import type { IConfigItem } from "@/types"
import { JoystickDefinition } from "@/types/definitions"
import { getDeviceFilterLabel } from "../deviceFilterLabel"

// Same shape as the backend payload: outputs have an Id and a Label but no Name
const joystick = {
  InstanceName: "Logitech Multi Panel",
  Inputs: [
    { Id: "7", Name: "Button 7", Label: "AP", Type: "Button" },
    { Id: "8", Name: "Button 8", Label: "HDG", Type: "Button" },
  ],
  Outputs: [
    { Id: "AP", Label: "AP", Byte: 11, Bit: 0 },
    { Id: "HDG", Label: "HDG", Byte: 11, Bit: 1 },
    { Id: "LCD ALT", Label: "LCD Alt", Type: "LcdDisplay", Byte: 1, Bit: 0 },
  ],
} as unknown as JoystickDefinition

const createItem = (controllerName?: string, deviceName?: string) =>
  ({
    GUID: "item",
    Controller: controllerName != null ? { Name: controllerName } : undefined,
    Device: deviceName != null ? { Name: deviceName } : undefined,
  }) as unknown as IConfigItem

const getLabel = (item: IConfigItem) =>
  getDeviceFilterLabel(item, [joystick], [])

describe("getDeviceFilterLabel", () => {
  //#region Single device
  it("returns the label from the controller definition", () => {
    // Arrange
    const item = createItem("Logitech Multi Panel", "Button 7")

    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("AP")
  })

  it("returns the same label for an input and an output sharing it", () => {
    // Arrange
    const input = createItem("Logitech Multi Panel", "Button 7")
    const output = createItem("Logitech Multi Panel", "AP")

    // Act
    const labels = [input, output].map(getLabel)

    // Assert
    expect(labels).toEqual(["AP", "AP"])
  })

  it("keeps the Id a joystick LCD is stored with", () => {
    // Arrange
    const item = createItem("Logitech Multi Panel", "LCD ALT")

    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("LCD ALT")
  })

  it("returns the device name if the controller has no definition", () => {
    // Arrange
    const item = createItem("ProtoBoard-v2", "LED 2")

    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("LED 2")
  })
  //#endregion

  //#region Multiple devices
  it.each(["AP|HDG", "AP | HDG"])(
    "keeps the labels joystick outputs are stored with: %s",
    (deviceName) => {
      // Arrange
      const item = createItem("Logitech Multi Panel", deviceName)

      // Act
      const label = getLabel(item)

      // Assert
      expect(label).toBe(deviceName)
    },
  )

  it("keeps multi-device names without labels unchanged", () => {
    // Arrange
    const item = createItem("ProtoBoard-v2", "Output 1 | Output 2")

    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("Output 1 | Output 2")
  })
  //#endregion

  //#region No device
  it.each([
    ["no device", createItem("Logitech Multi Panel")],
    ["an empty device name", createItem("Logitech Multi Panel", "")],
    ["no controller and no device", createItem()],
  ])("returns '-' for an item with %s", (_, item) => {
    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("-")
  })

  it("returns '-' for an item with an input action but no device", () => {
    // Arrange
    const item = {
      ...createItem("Logitech Multi Panel"),
      ButtonInputConfig: {},
    } as unknown as IConfigItem

    // Act
    const label = getLabel(item)

    // Assert
    expect(label).toBe("-")
  })
  //#endregion
})
