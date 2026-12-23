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
})
