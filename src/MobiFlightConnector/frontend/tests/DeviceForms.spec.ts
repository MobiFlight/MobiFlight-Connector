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
})
