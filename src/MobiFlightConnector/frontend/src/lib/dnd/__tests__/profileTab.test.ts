import { describe, it, expect } from "vitest"
import { getProfileTabShiftX } from "../profileTab"

describe("getProfileTabShiftX", () => {
  const WIDTH = 120
  const shiftsFor = (activeIndex: number, overIndex: number, count = 5) =>
    Array.from({ length: count }, (_, index) =>
      getProfileTabShiftX(index, activeIndex, overIndex, WIDTH),
    )

  it("does not shift any tab when nothing is dragged", () => {
    expect(shiftsFor(-1, 2)).toEqual([0, 0, 0, 0, 0])
  })

  it("does not shift any tab when the pointer is outside the tabs", () => {
    expect(shiftsFor(1, -1)).toEqual([0, 0, 0, 0, 0])
  })

  it("does not shift any tab when the dragged tab is over its own slot", () => {
    expect(shiftsFor(2, 2)).toEqual([0, 0, 0, 0, 0])
  })

  it("moves the tabs between the dragged tab and the target to the left when dragging right", () => {
    // Tab 1 dragged over tab 3: tabs 2 and 3 fill the slot of tab 1
    expect(shiftsFor(1, 3)).toEqual([0, 0, -WIDTH, -WIDTH, 0])
  })

  it("moves the tabs between the target and the dragged tab to the right when dragging left", () => {
    // Tab 3 dragged over tab 1: tabs 1 and 2 make room at the target
    expect(shiftsFor(3, 1)).toEqual([0, WIDTH, WIDTH, 0, 0])
  })

  it("never moves the dragged tab itself", () => {
    expect(getProfileTabShiftX(1, 1, 3, WIDTH)).toBe(0)
    expect(getProfileTabShiftX(3, 3, 1, WIDTH)).toBe(0)
  })
})
