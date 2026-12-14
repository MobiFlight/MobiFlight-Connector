import { describe, it, expect } from "vitest"
import { hasInputAction } from "../configItem"
import type { OutputConfigItem } from "@/types/config"

const createOutputItem = (item: Partial<OutputConfigItem>): OutputConfigItem =>
  ({ GUID: "item", Name: "Item", ...item }) as OutputConfigItem

describe("hasInputAction", () => {
  it("should return true when an input config is set and no controller is set", () => {
    // Arrange
    const buttonItem = createOutputItem({ ButtonInputConfig: {} })
    const analogItem = createOutputItem({ AnalogInputConfig: {} })

    // Act & Assert
    expect(hasInputAction(buttonItem)).toBe(true)
    expect(hasInputAction(analogItem)).toBe(true)
  })

  it("should return false when a controller is set even if an input config is set", () => {
    // Arrange
    const item = createOutputItem({
      Controller: { Name: "Mega", Serial: "SN-1234" },
      ButtonInputConfig: {},
    })

    // Act
    const result = hasInputAction(item)

    // Assert
    expect(result).toBe(false)
  })

  it("should return false when no input config is set", () => {
    // Arrange
    const item = createOutputItem({})

    // Act
    const result = hasInputAction(item)

    // Assert
    expect(result).toBe(false)
  })
})
