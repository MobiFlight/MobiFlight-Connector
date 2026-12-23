import { test, expect } from "./fixtures"
import type { ControllerManagementPage } from "./fixtures/ControllerManagementPage"

/** Opens the device configuration of a controller and tracks what Apply changes uploads */
const openDeviceConfiguration = async (
  controllerManagementPage: ControllerManagementPage,
  controllerName: "Overhead Panel" | "Radio Panel",
) => {
  const { mobiFlightPage } = controllerManagementPage
  const { page } = mobiFlightPage
  await controllerManagementPage.gotoPage()
  await mobiFlightPage.trackCommand("CommandControllerAction")
  await controllerManagementPage.initWithDeviceConfigurations()
  await page.getByRole("link", { name: controllerName }).click()
  await page.getByRole("link", { name: "Edit device configuration" }).click()

  return {
    name: page.getByLabel("Name", { exact: true }),
    openAddDevice: async () => {
      await page.getByRole("button", { name: "Add device" }).click()
      return page.getByRole("dialog", { name: "Add device" })
    },
    applyChanges: async () => {
      await page.getByRole("button", { name: "Apply changes" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      return (command?.payload as { devices: unknown[] }).devices
    },
  }
}

test.describe("Device Forms", () => {
  test("Device form edits a servo", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Radio Panel",
    )
    const pin = page.getByLabel("Pin", { exact: true })

    await test.step("Add a servo with the first free pin", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Servo/ }).click()
      await expect(name).toHaveValue("Servo")
      await expect(pin).toHaveText("2")
    })

    await test.step("Change the pin", async () => {
      await pin.click()
      await page.getByRole("option", { name: "4" }).click()
      await expect(pin).toHaveText("4")
    })

    await test.step("Upload the servo", async () => {
      expect(await applyChanges()).toEqual([
        { Type: "Servo", Name: "Servo", DataPin: "4" },
      ])
    })

    await test.step("Grey out the type when the limit is reached", async () => {
      const drawer = await openAddDevice()
      await expect(
        drawer.getByRole("button", {
          name: "Servo You have reached the limit of 1 for this board",
        }),
      ).toBeDisabled()
    })
  })

  test("Device form edits an output shift register", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Radio Panel",
    )
    const latchPin = page.getByLabel("Latch pin")
    const clockPin = page.getByLabel("Clock pin")
    const dataPin = page.getByLabel("Data pin")
    const registerCount = page.getByLabel("Number of 8-bit registers")

    await test.step("Add an output shift register with the first free pins", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Output Shift/ }).click()
      await expect(name).toHaveValue("ShiftRegister")
      await expect(dataPin).toHaveText("2")
      await expect(clockPin).toHaveText("3")
      await expect(latchPin).toHaveText("4")
      await expect(registerCount).toHaveText("1")
    })

    await test.step("Change the number of registers", async () => {
      await registerCount.click()
      await expect(page.getByRole("option")).toHaveText(["1", "2", "3", "4"])
      await page.getByRole("option", { name: "3" }).click()
      await expect(registerCount).toHaveText("3")
    })

    await test.step("Keep the number when it is selected again", async () => {
      await registerCount.click()
      await page.getByRole("option", { name: "3" }).click()
      await expect(registerCount).toHaveText("3")
    })

    await test.step("Upload the output shift register", async () => {
      expect(await applyChanges()).toEqual([
        {
          Type: "ShiftRegister",
          Name: "ShiftRegister",
          LatchPin: "4",
          ClockPin: "3",
          DataPin: "2",
          NumModules: "3",
        },
      ])
    })
  })

  test("Device form edits an input shift register", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Radio Panel",
    )
    const registerCount = page.getByLabel("Number of 8-bit registers")

    await test.step("Add an input shift register with the first free pins", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Input Shift/ }).click()
      await expect(name).toHaveValue("InputShifter")
      await expect(page.getByLabel("Data pin")).toHaveText("2")
      await expect(page.getByLabel("Clock pin")).toHaveText("3")
      await expect(page.getByLabel("Latch pin")).toHaveText("4")
    })

    await test.step("Change the number of registers and upload it", async () => {
      await registerCount.click()
      await page.getByRole("option", { name: "2" }).click()
      await expect(registerCount).toHaveText("2")
      expect(await applyChanges()).toEqual([
        {
          Type: "InputShiftRegister",
          Name: "InputShifter",
          LatchPin: "4",
          ClockPin: "3",
          DataPin: "2",
          NumModules: "2",
        },
      ])
    })
  })

  test("Device form edits a 7-segment display", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Radio Panel",
    )
    const csPin = page.getByLabel("CS pin")
    const displayType = page.getByLabel("Display type")
    const moduleCount = page.getByLabel("Number of modules")
    const brightness = page
      .getByRole("group", { name: "Brightness" })
      .getByRole("slider")

    await test.step("Add a 7-segment display with the first free pins", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^7-Segment/ }).click()
      await expect(name).toHaveValue("LedModule")
      await expect(page.getByLabel("DIN pin")).toHaveText("2")
      await expect(csPin).toHaveText("3")
      await expect(page.getByLabel("CLK pin")).toHaveText("4")
      await expect(displayType).toHaveText("MAX7219 / MAX7221")
    })

    await test.step("Change the number of modules and the brightness", async () => {
      await moduleCount.click()
      await page.getByRole("option", { name: "8" }).click()
      await expect(moduleCount).toHaveText("8")
      await brightness.press("ArrowLeft")
      await expect(page.getByText("Brightness (14)")).toBeVisible()
      expect(await applyChanges()).toEqual([
        {
          Type: "LedModule",
          Name: "LedModule",
          ModelType: "0",
          DinPin: "2",
          ClsPin: "3",
          ClkPin: "4",
          Brightness: 14,
          NumModules: "8",
        },
      ])
    })

    await test.step("Show no CS pin and number of modules for a TM1637", async () => {
      await displayType.click()
      await page.getByRole("option", { name: "TM1637, 6 digits" }).click()
      await expect(csPin).toHaveCount(0)
      await expect(moduleCount).toHaveCount(0)
      expect(await applyChanges()).toMatchObject([
        { ModelType: "254", ClsPin: "0", NumModules: "1" },
      ])
    })

    await test.step("Get the free pin back for a MAX7219", async () => {
      await displayType.click()
      await page.getByRole("option", { name: "MAX7219" }).click()
      await expect(csPin).toHaveText("3")
    })

    await test.step("Grey out the MAX7219 when no pin is free for CS", async () => {
      await displayType.click()
      await page.getByRole("option", { name: "TM1637, 4 digits" }).click()
      await expect(csPin).toHaveCount(0)
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Button/ }).click()
      await expect(name).toHaveValue("Button")
      await page.getByRole("button", { name: "LedModule" }).click()
      await displayType.click()
      await expect(page.getByRole("option", { name: "MAX7219" })).toBeDisabled()
    })
  })
})
