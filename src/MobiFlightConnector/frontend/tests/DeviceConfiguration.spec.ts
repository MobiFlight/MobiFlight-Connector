import { Page } from "@playwright/test"
import { test, expect } from "./fixtures"
import { CommandConfigContextMenu } from "../src/types/commands"

const uploadJob = {
  Serial: "SN-OVERHEAD",
  Name: "Overhead Panel",
  Step: "UploadDeviceConfiguration",
  StepNumber: 1,
  StepCount: 1,
} as const

/** Types a new name and leaves the field, because the change only counts then */
const changeName = async (page: Page, newName: string) => {
  const name = page.getByLabel("Name", { exact: true })
  await name.fill(newName)
  await name.blur()
  await expect(
    page.getByRole("region", { name: newName, exact: true }),
  ).toBeVisible()
}

test.describe("Device Configuration", () => {
  test("Controller Management - Device configuration lists the devices with their pins", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    const editButton = page.getByRole("link", {
      name: "Edit device configuration",
    })
    const devices = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const filter = page.getByRole("textbox", { name: "Filter by name or pin" })
    const emptyHint = "Add your first device to get started."
    const addButton = page.getByRole("button", { name: "Add device" })

    await test.step("Offer the device configuration only for MobiFlight controllers", async () => {
      await page.getByRole("link", { name: "Yoke" }).click()
      await expect(page.getByRole("heading", { name: "Yoke" })).toBeVisible()
      await expect(editButton).toHaveCount(0)

      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await editButton.click()
      await expect(page).toHaveURL(/\/controllers\/SN-OVERHEAD\/config\/0$/)
      await expect(
        page.getByRole("heading", { name: "Edit device configuration" }),
      ).toBeVisible()
      await expect(addButton).toHaveCount(1)
    })

    await test.step("Show every device with its type and pins in the order of the configuration", async () => {
      await expect(devices).toHaveText([
        /Battery master.*Button.*22/,
        /Heading knob.*Encoder.*31 · 30/,
        /Gear down LED.*Output.*8/,
        /Altimeter display.*LCD Display.*0x27/,
        // a stepper in driver mode repeats pins 1 and 2 as pins 3 and 4
        /Flaps gauge.*Stepper.*2 · 3$/,
        /Switches.*Input Multiplexer.*44 · 45 · 46 · 47 · 48/,
      ])
    })

    await test.step("Filter by part of the name", async () => {
      await filter.fill("KNOB")
      await expect(devices).toHaveText([/Heading knob/])
    })

    await test.step("Filter by a pin without matching longer pin numbers", async () => {
      await filter.fill("3")
      await expect(devices).toHaveText([/Flaps gauge/])
      await filter.fill("30")
      await expect(devices).toHaveText([/Heading knob/])
    })

    await test.step("Show a hint when nothing matches", async () => {
      await filter.fill("does not exist")
      await expect(devices).toHaveCount(0)
      await expect(
        page.getByText("No devices match your filter."),
      ).toBeVisible()
    })

    await test.step("Return to the details with the back arrow", async () => {
      await page.getByRole("button", { name: "Go back" }).click()
      await expect(page).toHaveURL(/\/controllers\/SN-OVERHEAD$/)
    })

    await test.step("Show a hint for a controller without devices", async () => {
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await editButton.click()
      await expect(page).toHaveURL(/\/controllers\/SN-RADIO\/config\/0$/)
      await expect(
        page.getByRole("heading", { name: "No devices yet" }),
      ).toBeVisible()
      await expect(page.getByText(emptyHint)).toBeVisible()
      await expect(addButton).toHaveCount(1)
      await expect(filter).toBeDisabled()
    })
  })

  test("Controller Management - Device form edits the selected device", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const devices = page.getByRole("list", { name: "Devices" })
    const rows = devices.getByRole("listitem")
    const name = page.getByLabel("Name", { exact: true })
    const pin = page.getByLabel("Pin", { exact: true })
    const applyButton = page.getByRole("button", { name: "Apply changes" })

    await test.step("Select the first device", async () => {
      await expect(name).toHaveValue("Battery master")
      await expect(pin).toHaveText("22")
    })

    await test.step("Select another device", async () => {
      await devices.getByRole("button", { name: "Gear down LED" }).click()
      await expect(name).toHaveValue("Gear down LED")
      await expect(pin).toHaveText("8")
      await expect(page).toHaveURL(/\/controllers\/SN-OVERHEAD\/config\/2$/)
    })

    await test.step("Go back to the previous device and forward again", async () => {
      await page.goBack()
      await expect(name).toHaveValue("Battery master")
      await page.goForward()
      await expect(name).toHaveValue("Gear down LED")
    })

    await test.step("Go back only once when the same device is selected again", async () => {
      await devices.getByRole("button", { name: "Gear down LED" }).click()
      await page.goBack()
      await expect(name).toHaveValue("Battery master")
      await page.goForward()
      await expect(name).toHaveValue("Gear down LED")
    })

    await test.step("Show all pins, with the used ones disabled", async () => {
      await pin.click()
      const options = page.getByRole("option")
      await expect(options).toHaveText([
        "2",
        "3",
        "8",
        "20",
        "21",
        "22",
        "23",
        "A0",
        "A1",
      ])
      // its own pin stays enabled; the LCD display uses 20 and 21
      const enabledOptions = page.getByRole("option", { disabled: false })
      await expect(enabledOptions).toHaveText(["8", "23", "A0", "A1"])
      await page.keyboard.press("Escape")
    })

    await test.step("Change the pin of a device", async () => {
      await pin.click()
      await page.getByRole("option", { name: "23" }).click()
      await expect(pin).toHaveText("23")
      await expect(rows.nth(2)).toHaveText(/^Gear down LED.*23$/)
      await expect(applyButton).toBeVisible()
    })

    await test.step("Keep the pin when it is selected again", async () => {
      await pin.click()
      await page.getByRole("option", { name: "23" }).click()
      await expect(pin).toHaveText("23")
    })

    await test.step("Change the name of a device", async () => {
      await devices.getByRole("button", { name: "Battery master" }).click()
      await expect(name).toHaveValue("Battery master")
      await changeName(page, "Battery 1")
      await expect(rows.first()).toHaveText(/^Battery 1.*22$/)
      await expect(applyButton).toBeVisible()
    })

    await test.step("Change the name back", async () => {
      await changeName(page, "Battery master")
      await expect(rows.first()).toHaveText(/^Battery master.*22$/)
      await expect(applyButton).toBeVisible()
    })

    await test.step("Select a new device right away, with the pin that is free now", async () => {
      await page.getByRole("button", { name: "Add device" }).click()
      await page.getByRole("button", { name: /^Button Push/ }).click()
      await expect(name).toHaveValue("Button")
      await expect(pin).toHaveText("8")
    })

    await test.step("Discard the changes", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await expect(rows).toHaveCount(6)
      await expect(rows.nth(2)).toHaveText(/^Gear down LED.*8$/)
      await expect(applyButton).toHaveCount(0)
    })

    await test.step("Close the form and open it again", async () => {
      await page.getByRole("button", { name: "Close" }).click()
      await expect(name).toHaveCount(0)
      await expect(page).toHaveURL(/\/controllers\/SN-OVERHEAD\/config$/)
      await expect(rows).toHaveCount(6)
      await expect(devices.locator("[aria-current]")).toHaveCount(0)
      await page.goBack()
      await expect(name).toHaveValue("Battery master")
      await page.goForward()
      await expect(name).toHaveCount(0)
      await devices.getByRole("button", { name: "Heading knob" }).click()
      await expect(name).toHaveValue("Heading knob")
    })

    await test.step("Keep the form closed when the changes are discarded", async () => {
      await changeName(page, "Heading")
      await page.getByRole("button", { name: "Close" }).click()
      await page.getByRole("button", { name: "Discard changes" }).click()
      await expect(applyButton).toHaveCount(0)
      await expect(name).toHaveCount(0)
    })

    await test.step("Offer nothing to apply when a change is undone by hand", async () => {
      await devices.getByRole("button", { name: "Battery master" }).click()
      await expect(name).toHaveValue("Battery master")
      await changeName(page, "Battery 1")
      await expect(applyButton).toBeVisible()
      await changeName(page, "Battery master")
      await expect(applyButton).toHaveCount(0)
    })
  })

  test("Controller Management - Device form edits an encoder", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Radio Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const leftPin = page.getByLabel("Left pin")
    const rightPin = page.getByLabel("Right pin")
    const encoderType = page.getByLabel("Encoder type")

    await test.step("Add an encoder with the first two free pins", async () => {
      await page.getByRole("button", { name: "Add device" }).click()
      await page.getByRole("button", { name: /^Encoder/ }).click()
      await expect(page.getByLabel("Name", { exact: true })).toHaveValue(
        "Encoder",
      )
      await expect(leftPin).toHaveText("2")
      await expect(rightPin).toHaveText("3")
      await expect(encoderType).toHaveText("1 detent per cycle (11)")
      await expect(rows).toHaveText([/^Encoder.*2 · 3$/])
    })

    await test.step("Don't offer the pin of the other direction", async () => {
      await leftPin.click()
      await expect(page.getByRole("option", { disabled: false })).toHaveText([
        "2",
        "4",
      ])
      await page.getByRole("option", { name: "4" }).click()
      await expect(leftPin).toHaveText("4")
      await rightPin.click()
      await page.getByRole("option", { name: "2" }).click()
      await expect(rows).toHaveText([/^Encoder.*4 · 2$/])
    })

    await test.step("Swap the direction", async () => {
      const swapButton = page.getByRole("button", { name: "Swap direction" })
      await swapButton.click()
      await expect(leftPin).toHaveText("2")
      await expect(rightPin).toHaveText("4")
      await expect(rows).toHaveText([/^Encoder.*2 · 4$/])
      await swapButton.click()
      await expect(rows).toHaveText([/^Encoder.*4 · 2$/])
    })

    await test.step("Change the encoder type", async () => {
      await encoderType.click()
      await expect(page.getByRole("option")).toHaveText([
        "1 detent per cycle (11)",
        "1 detent per cycle (00)",
        "2 detents per cycle (00, 11)",
        "2 detents per cycle (01, 10)",
        "4 detents per cycle",
      ])
      await page.getByRole("option", { name: "4 detents per cycle" }).click()
      await expect(encoderType).toHaveText("4 detents per cycle")
    })

    await test.step("Upload the encoder", async () => {
      await page.getByRole("button", { name: "Apply changes" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toEqual({
        action: "uploadDeviceConfiguration",
        serial: "SN-RADIO",
        devices: [
          {
            Type: "Encoder",
            Name: "Encoder",
            PinLeft: "4",
            PinRight: "2",
            EncoderType: "4",
          },
        ],
      })
    })

    await test.step("Show the settings of an existing encoder", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await page.getByRole("button", { name: "Go back" }).click()
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await page
        .getByRole("link", { name: "Edit device configuration" })
        .click()
      await page.getByRole("button", { name: "Heading knob" }).click()
      await expect(encoderType).toHaveText("1 detent per cycle (11)")
    })
  })

  test("Controller Management - Device form edits an analog input", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const addButton = page.getByRole("button", { name: "Add device" })
    const name = page.getByLabel("Name", { exact: true })
    const pin = page.getByLabel("Pin", { exact: true })
    const sensitivity = page
      .getByRole("group", { name: "Sensitivity" })
      .getByRole("slider")

    await test.step("Add an analog input with the first free analog pin", async () => {
      await addButton.click()
      await page
        .getByRole("dialog")
        .getByRole("button", { name: /^Analog/ })
        .click()
      await expect(name).toHaveValue("Analog Input")
      await expect(pin).toHaveText("A0")
      await expect(sensitivity).toHaveAttribute("aria-valuenow", "5")
    })

    await test.step("Offer only analog pins", async () => {
      await pin.click()
      await expect(page.getByRole("option")).toHaveText(["A0", "A1"])
      await page.getByRole("option", { name: "A1" }).click()
      await expect(pin).toHaveText("A1")
    })

    await test.step("Change the sensitivity", async () => {
      await sensitivity.press("ArrowRight")
      await expect(page.getByText("Sensitivity (6)")).toBeVisible()
    })

    await test.step("Upload the analog input", async () => {
      await page.getByRole("button", { name: "Apply changes" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        devices: [
          ...Array(6).fill({}),
          {
            Type: "AnalogInput",
            Name: "Analog Input",
            Pin: "55",
            Sensitivity: "6",
          },
        ],
      })
    })

    await test.step("Grey out the type when no analog pin is free", async () => {
      await addButton.click()
      await page
        .getByRole("dialog")
        .getByRole("button", { name: /^Analog/ })
        .click()
      await expect(name).toHaveValue("Analog Input 1")
      await expect(pin).toHaveText("A0")
      await addButton.click()
      await expect(
        page.getByRole("dialog").getByRole("button", {
          name: "Analog Input There are not enough free pins left",
        }),
      ).toBeDisabled()
    })
  })

  test("Controller Management - Device names are checked before the changes are applied", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const devices = page.getByRole("list", { name: "Devices" })
    const name = page.getByLabel("Name", { exact: true })
    const applyButton = page.getByRole("button", { name: "Apply changes" })

    await test.step("Show a problem when the user leaves the field", async () => {
      await name.fill("Battery: 1")
      await expect(name).toHaveAttribute("aria-invalid", "false")
      await name.blur()
      await expect(name).toHaveAccessibleDescription(
        "These characters are not allowed: : . ; , # / |",
      )
    })

    await test.step("Show the problem again after closing the device", async () => {
      await page.getByRole("button", { name: "Close", exact: true }).click()
      await expect(name).toBeHidden()
      await devices.getByRole("button", { name: "Battery: 1" }).click()
      await expect(name).toHaveAttribute("aria-invalid", "true")
    })

    await test.step("Show the problem of another device", async () => {
      await devices.getByRole("button", { name: "Heading knob" }).click()
      await expect(name).toHaveValue("Heading knob")
      await applyButton.click()
      await expect(name).toHaveValue("Battery: 1")
      await expect(name).toHaveAttribute("aria-invalid", "true")
      await expect(name).toHaveAccessibleDescription(
        "These characters are not allowed: : . ; , # / |",
      )
    })

    await test.step("Update the problem when the user leaves the field", async () => {
      await name.fill("")
      await name.blur()
      await expect(name).toHaveAccessibleDescription("Please enter a name.")
      await name.fill("1234567890123456789012345")
      await name.blur()
      await expect(name).toHaveAccessibleDescription(
        "The name can have up to 24 characters.",
      )
      await name.fill("123456789012345678901234")
      await name.blur()
      await expect(name).toHaveAttribute("aria-invalid", "false")
    })

    for (const character of [":", ".", ";", ",", "#", "/", "|"]) {
      await test.step(`Don't allow ${character} in a name`, async () => {
        await name.fill(`A${character}B`)
        await name.blur()
        await expect(name).toHaveAttribute("aria-invalid", "true")
      })
    }

    await test.step("Stay on the device that got a used name", async () => {
      await changeName(page, "Battery master")
      await devices.getByRole("button", { name: "Heading knob" }).click()
      await expect(name).toHaveValue("Heading knob")
      await changeName(page, "Battery master")
      await applyButton.click()
      await expect(devices.getByRole("listitem").nth(1)).toHaveAttribute(
        "aria-current",
        "true",
      )
      await expect(name).toHaveAccessibleDescription(
        "Another device already has this name.",
      )
    })

    await test.step("Show no problem after Discard", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await expect(name).toHaveValue("Battery master")
      await expect(name).toHaveAttribute("aria-invalid", "false")
    })
  })

  test("Controller Management - Apply changes uploads the device configuration", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const name = page.getByLabel("Name", { exact: true })
    const applyButton = page.getByRole("button", { name: "Apply changes" })
    const discardButton = page.getByRole("button", { name: "Discard changes" })
    const failure = page.getByText("Uploading the device configuration failed.")
    await test.step("Don't upload while a name has a problem", async () => {
      await changeName(page, "Battery: 1")
      await applyButton.click()
      await expect(name).toHaveAttribute("aria-invalid", "true")
      expect(await mobiFlightPage.getTrackedCommands()).toHaveLength(0)
    })

    await test.step("Upload all devices", async () => {
      await changeName(page, "Battery 1")
      await applyButton.click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        action: "uploadDeviceConfiguration",
        serial: "SN-OVERHEAD",
        devices: [
          { Type: "Button", Name: "Battery 1", Pin: "22" },
          { Type: "Encoder", Name: "Heading knob" },
          { Type: "Output", Name: "Gear down LED" },
          { Type: "LcdDisplay", Name: "Altimeter display" },
          { Type: "Stepper", Name: "Flaps gauge" },
          {
            Type: "InputMultiplexer",
            Name: "Switches",
            Selector: { PinSx: ["45", "46", "47", "48"] },
          },
        ],
      })
    })

    await test.step("Keep the changes, read-only, while the upload runs", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(undefined, {
        ...uploadJob,
        Failed: false,
      })
      await expect(
        page.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toBeVisible()
      await expect(name).toHaveValue("Battery 1")
      await expect(name).toBeDisabled()
      await expect(applyButton).toBeDisabled()
      await expect(discardButton).toBeDisabled()
    })

    await test.step("Keep the changes after the upload failed", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(undefined, {
        ...uploadJob,
        Failed: true,
      })
      await expect(failure).toBeVisible()
      await expect(name).toHaveValue("Battery 1")
      await expect(name).toBeEnabled()
    })

    await test.step("Upload the current changes on the next try", async () => {
      await changeName(page, "Battery 2")
      await applyButton.click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        action: "uploadDeviceConfiguration",
        devices: [{ Name: "Battery 2" }, {}, {}, {}, {}, {}],
      })
    })

    await test.step("Show the devices of the controller after the upload succeeded", async () => {
      await controllerManagementPage.initWithDeviceConfigurations()
      await mobiFlightPage.publishMessage({
        key: "FirmwareJobFinished",
        payload: {
          Serial: "SN-OVERHEAD",
          ControllerSerial: "SN-OVERHEAD",
          Step: "UploadDeviceConfiguration",
        },
      })
      await expect(
        page.getByText("Successfully applied device configuration"),
      ).toBeVisible()
      await expect(failure).toHaveCount(0)
      await expect(applyButton).toHaveCount(0)
      await expect(name).toHaveValue("Battery master")
    })

    await test.step("Upload an empty device configuration", async () => {
      for (let count = 5; count >= 0; count--) {
        await page.getByRole("button", { name: "Remove" }).click()
        await expect(rows).toHaveCount(count)
      }
      await applyButton.click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toEqual({
        action: "uploadDeviceConfiguration",
        serial: "SN-OVERHEAD",
        devices: [],
      })
    })
  })

  test("Controller Management - Device configuration lights up used inputs", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await mobiFlightPage.trackCommand("CommandWatchController")
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const button = rows.filter({ hasText: "Battery master" })
    const encoder = rows.filter({ hasText: "Heading knob" })
    const multiplexer = rows.filter({ hasText: "Switches" })

    await test.step("Ask for the input events of the controller", async () => {
      await expect(rows).toHaveCount(6)
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toEqual({ serial: "SN-OVERHEAD" })
    })

    await test.step("Light up a pressed button with its event", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Battery master",
        "Button",
        "PRESS",
        0,
      )
      await expect(button).toHaveAttribute("data-active", "true")
      await expect(button).toContainText("Press")
      await expect(encoder).not.toHaveAttribute("data-active")
    })

    await test.step("Keep the last event after the highlight ends", async () => {
      await expect(button).not.toHaveAttribute("data-active")
      await expect(button).toContainText("Press")
    })

    await test.step("Show the event of a turned encoder", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Heading knob",
        "Encoder",
        "LEFT_FAST",
        1,
      )
      await expect(encoder).toContainText("Left fast")
    })

    await test.step("Show which input of a multiplexer was used last", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Switches:12",
        "Button",
        "PRESS",
        0,
      )
      await expect(multiplexer).toHaveAttribute("data-active", "true")
      await expect(multiplexer).toContainText("12 · Press")
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Switches:3",
        "Button",
        "RELEASE",
        1,
      )
      await expect(multiplexer).toContainText("3 · Release")
    })

    await test.step("Show the position of an analog input once it moves", async () => {
      await page.getByRole("button", { name: "Add device" }).click()
      await page
        .getByRole("dialog", { name: "Add device" })
        .getByRole("button", { name: /^Analog Input/ })
        .click()
      const position = page.getByRole("progressbar", { name: "Analog Input" })
      await expect(rows).toHaveCount(7)
      await expect(position).toHaveCount(0)
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Analog Input",
        "AnalogInput",
        null,
        1023,
      )
      await expect(position).toHaveAttribute("aria-valuenow", "100")
    })
  })

  test("Controller Management - Device configuration reorders the devices", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const name = page.getByLabel("Name", { exact: true })
    const discardButton = page.getByRole("button", { name: "Discard changes" })
    const filter = page.getByRole("textbox", { name: "Filter by name or pin" })
    const getRow = (deviceName: string) => rows.filter({ hasText: deviceName })

    const drag = async (deviceName: string, targetName: string) => {
      // hovering waits until the row doesn't move anymore
      await getRow(targetName).hover()
      const target = (await getRow(targetName).boundingBox())!
      const x = target.x + target.width / 2
      await getRow(deviceName).hover()
      await page.mouse.down()
      await page.mouse.move(x, target.y, { steps: 5 })
      await page.mouse.move(x, target.y + target.height / 2, { steps: 5 })
    }

    await test.step("Drag a device to another position and select it", async () => {
      await expect(name).toHaveValue("Battery master")
      await drag("Heading knob", "Altimeter display")
      await expect(rows.nth(3)).toContainText("Heading knob")
      await page.mouse.up()
      await expect(name).toHaveValue("Heading knob")
      await expect(page).toHaveURL(/\/config\/3$/)
      await expect(rows).toContainText([
        "Battery master",
        "Gear down LED",
        "Altimeter display",
        "Heading knob",
        "Flaps gauge",
        "Switches",
      ])
    })

    await test.step("Upload the devices in the new order", async () => {
      await page.getByRole("button", { name: "Apply changes" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        devices: [
          { Name: "Battery master" },
          { Name: "Gear down LED" },
          { Name: "Altimeter display" },
          { Name: "Heading knob" },
          { Name: "Flaps gauge" },
          { Name: "Switches" },
        ],
      })
    })

    await test.step("Select a device with a click after a drag", async () => {
      await getRow("Gear down LED").getByText("Gear down LED").click()
      await expect(name).toHaveValue("Gear down LED")
    })

    await test.step("Restore the order with Discard", async () => {
      await discardButton.click()
      await expect(rows.nth(1)).toContainText("Heading knob")
      await expect(rows.nth(3)).toContainText("Altimeter display")
    })

    await test.step("Keep the order when a drag is canceled", async () => {
      await drag("Heading knob", "Altimeter display")
      await expect(rows.nth(3)).toContainText("Heading knob")
      await page.keyboard.press("Escape")
      await page.mouse.up()
      await expect(rows.nth(1)).toContainText("Heading knob")
      await expect(discardButton).toHaveCount(0)
      await expect(name).toHaveValue("Battery master")
    })

    await test.step("Move a device with the keyboard", async () => {
      const row = getRow("Battery master").getByRole("button", {
        name: "Battery master",
      })
      // Space does nothing until the drag before is completely finished
      await expect(async () => {
        await row.press("Space")
        await expect(row).toHaveAttribute("aria-pressed", "true", {
          timeout: 500,
        })
      }).toPass()
      await page.keyboard.press("ArrowDown")
      await expect(rows.nth(0)).not.toContainText("Battery master")
      await page.keyboard.press("Space")
      await expect(discardButton).toBeVisible()
      await expect(name).toHaveValue("Battery master")
      await discardButton.click()
      await expect(rows.nth(0)).toContainText("Battery master")
    })

    await test.step("Don't move devices while the list is filtered", async () => {
      await filter.fill("e")
      await drag("Heading knob", "Altimeter display")
      await page.mouse.up()
      await filter.fill("")
      await expect(rows.nth(1)).toContainText("Heading knob")
      await expect(discardButton).toHaveCount(0)
    })

    await test.step("Don't move devices while the view is read-only", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(undefined, {
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UploadDeviceConfiguration",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      })
      await expect(name).toBeDisabled()
      await drag("Heading knob", "Altimeter display")
      await page.mouse.up()
      await expect(rows.nth(1)).toContainText("Heading knob")
      await expect(discardButton).toHaveCount(0)
    })
  })

  test("Controller Management - Device configuration asks before leaving with changes", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    const editButton = page.getByRole("link", {
      name: "Edit device configuration",
    })
    const name = page.getByLabel("Name", { exact: true })
    const goBackButton = page.getByRole("button", { name: "Go back" })
    const dialog = page.getByRole("dialog", { name: "Discard changes?" })
    const editorUrl = /\/controllers\/SN-OVERHEAD\/config\/0$/
    const detailsUrl = /\/controllers\/SN-OVERHEAD$/
    await page.getByRole("link", { name: "Overhead Panel" }).click()

    await test.step("Leave without asking when nothing changed", async () => {
      await editButton.click()
      await expect(name).toHaveValue("Battery master")
      await goBackButton.click()
      await expect(page).toHaveURL(detailsUrl)
      await expect(dialog).toHaveCount(0)
    })

    await test.step("Keep editing with all changes", async () => {
      await editButton.click()
      await changeName(page, "Battery 1")
      await goBackButton.click()
      await dialog.getByRole("button", { name: "Keep editing" }).click()
      await expect(dialog).toHaveCount(0)
      await expect(page).toHaveURL(editorUrl)
      await expect(name).toHaveValue("Battery 1")
    })

    await test.step("Discard the changes and leave", async () => {
      await goBackButton.click()
      await dialog.getByRole("button", { name: "Discard changes" }).click()
      await expect(page).toHaveURL(detailsUrl)
      await expect(dialog).toHaveCount(0)
      await editButton.click()
      await expect(name).toHaveValue("Battery master")
    })

    await test.step("Leave without asking while the changes are uploading", async () => {
      await changeName(page, "Battery 1")
      await controllerManagementPage.initWithDeviceConfigurations(undefined, {
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UploadDeviceConfiguration",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      })
      await expect(name).toBeDisabled()
      await goBackButton.click()
      await expect(page).toHaveURL(detailsUrl)
      await expect(dialog).toHaveCount(0)
    })
  })

  test("Controller Management - Device form removes the selected device", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const name = page.getByLabel("Name", { exact: true })
    const pin = page.getByLabel("Pin", { exact: true })
    const applyButton = page.getByRole("button", { name: "Apply changes" })
    const removeButton = page.getByRole("button", { name: "Remove" })
    const addButton = page.getByRole("button", { name: "Add device" })
    const buttonType = page.getByRole("button", { name: /^Button Push/ })

    await test.step("Remove a device and select the next one", async () => {
      await removeButton.click()
      await expect(rows).toHaveCount(5)
      await expect(name).toHaveValue("Heading knob")
      await expect(applyButton).toBeVisible()
    })

    await test.step("Offer the pin of the removed device again", async () => {
      await addButton.click()
      await buttonType.click()
      await expect(pin).toHaveText("22")
      await expect(applyButton).toBeVisible()
    })

    await test.step("Remove a new device", async () => {
      await removeButton.click()
      await expect(rows).toHaveCount(5)
      await expect(name).toHaveValue("Switches")
      await expect(applyButton).toBeVisible()
    })

    await test.step("Remove all devices", async () => {
      for (let count = 4; count >= 0; count--) {
        await removeButton.click()
        await expect(rows).toHaveCount(count)
      }
      await expect(
        page.getByRole("heading", { name: "No devices yet" }),
      ).toBeVisible()
      await expect(applyButton).toBeVisible()
    })

    await test.step("Bring the devices back with Discard", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await expect(rows).toHaveCount(6)
      await expect(name).toHaveValue("Battery master")
    })

    await test.step("Go back to the device that was selected before the removed one", async () => {
      await page.getByRole("button", { name: "Switches" }).click()
      await expect(name).toHaveValue("Switches")
      await removeButton.click()
      await expect(name).toHaveValue("Flaps gauge")
      await page.goBack()
      await expect(name).toHaveValue("Battery master")
      await expect(rows).toHaveCount(5)
    })
  })

  test("Controller Management - Add device drawer adds a device", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    const addButton = page.getByRole("button", { name: "Add device" })
    const drawer = page.getByRole("dialog", { name: "Add device" })
    const applyButton = page.getByRole("button", { name: "Apply changes" })
    const inputs = drawer.getByRole("region", { name: "Inputs" })
    const outputs = drawer.getByRole("region", { name: "Outputs" })
    const devices = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")

    await test.step("Open the drawer from the note for an empty device list", async () => {
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await page
        .getByRole("link", { name: "Edit device configuration" })
        .click()
      await addButton.click()
      await expect(inputs.getByRole("button")).toHaveCount(5)
      await expect(outputs.getByRole("button")).toHaveCount(6)
    })

    await test.step("Add a device with a click on its type", async () => {
      await inputs.getByRole("button", { name: /^Button/ }).click()
      await expect(drawer).toHaveCount(0)
      await expect(devices).toHaveText([/^Button.*2$/])
      await expect(applyButton).toBeVisible()
    })

    await test.step("Give the next devices a free name and the next free pin", async () => {
      await addButton.click()
      await outputs.getByRole("button", { name: /^Output LEDs/ }).click()
      await expect(applyButton).toBeVisible()
      await addButton.click()
      await expect(
        outputs.getByRole("button", {
          name: "You have reached the limit of 1 for this board",
        }),
      ).toBeDisabled()
      // an encoder needs two pins, a button only one
      await expect(
        inputs.getByRole("button", {
          name: "Encoder There are not enough free pins left",
        }),
      ).toBeDisabled()
      await inputs.getByRole("button", { name: /^Button/ }).click()
      await expect(devices).toHaveText([
        /^Button.*2$/,
        /^Output.*3$/,
        /^Button 1.*4$/,
      ])
    })

    await test.step("Grey out a type when no pin is free", async () => {
      await addButton.click()
      await expect(
        inputs.getByRole("button", {
          name: "Button There are not enough free pins left",
        }),
      ).toBeDisabled()
      await page.keyboard.press("Escape")
      await expect(drawer).toHaveCount(0)
    })

    await test.step("Discard the changes", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await expect(
        page.getByRole("heading", { name: "No devices yet" }),
      ).toBeVisible()
      await expect(applyButton).toHaveCount(0)
    })

    await test.step("Add a device to existing ones, with the filter cleared", async () => {
      await page.getByRole("button", { name: "Go back" }).click()
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await page
        .getByRole("link", { name: "Edit device configuration" })
        .click()
      const filter = page.getByRole("textbox", {
        name: "Filter by name or pin",
      })
      await filter.fill("Heading")
      await addButton.click()
      await inputs.getByRole("button", { name: /^Button/ }).click()
      await expect(filter).toHaveValue("")
      await expect(devices).toHaveCount(7)
      // the pins before it are used, 20 and 21 by the LCD display
      await expect(devices.last()).toHaveText(/^Button.*23$/)
    })

    await test.step("Keep the changes when the controller list is updated", async () => {
      await controllerManagementPage.initWithDeviceConfigurations()
      await expect(applyButton).toBeVisible()
    })
  })

  test("Controller Management - Device configuration offers to update outdated firmware", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const outdated = {
      Current: "2.5.1",
      Latest: "3.1.4",
      UpdateAvailable: true,
      CanResetBoard: true,
    }
    const note = page.getByText(
      "Firmware 2.5.1 is outdated. Update it to make changes.",
    )
    const updateButton = page.getByRole("button", { name: "Update firmware" })
    const addButton = page.getByRole("button", { name: "Add device" })

    await test.step("Update outdated firmware from the note", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(outdated)
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await page
        .getByRole("link", { name: "Edit device configuration" })
        .click()
      await expect(note).toBeVisible()
      await expect(addButton).toBeDisabled()
      await expect(page.getByLabel("Name", { exact: true })).toBeDisabled()
      await expect(page.getByLabel("Pin", { exact: true })).toBeDisabled()
      await expect(page.getByRole("button", { name: "Remove" })).toBeDisabled()
      // on both buttons and on the form
      await expect(
        page.getByTitle("Update the firmware to make changes."),
      ).toHaveCount(3)
      await updateButton.click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.key).toBe("CommandControllerAction")
      expect(command?.payload).toMatchObject({
        action: "updateFirmware",
        serial: "SN-OVERHEAD",
      })
    })

    await test.step("Show the progress instead of the button while the update runs", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(outdated, {
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      })
      await expect(
        page.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toHaveAttribute("aria-valuetext", "Step 1 of 1 · updating the firmware")
      await expect(updateButton).toHaveCount(0)
      await expect(addButton).toBeDisabled()
      await expect(
        page.getByTitle("Wait until the controller is ready."),
      ).toHaveCount(3)
    })

    await test.step("Keep the progress and the devices while the update disconnects the controller", async () => {
      await mobiFlightPage.publishMessage({
        key: "ConnectedControllers",
        payload: {
          Controllers: [
            {
              Name: "Overhead Panel",
              Serial: "SN-OVERHEAD",
              ConnectionStatus: "Disconnected",
              Enabled: true,
              Devices: [],
              FirmwareJob: {
                Serial: "SN-OVERHEAD",
                Name: "Overhead Panel",
                Step: "ReconnectController",
                StepNumber: 2,
                StepCount: 2,
                Failed: false,
              },
            },
          ],
        },
      })
      await expect(
        page.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toHaveAttribute(
        "aria-valuetext",
        "Step 2 of 2 · connecting to the controller",
      )
      await expect(
        page.getByRole("list", { name: "Devices" }).getByRole("listitem"),
      ).toHaveCount(6)
      await expect(
        page.getByText("Connect the controller to see its devices."),
      ).toHaveCount(0)
    })

    await test.step("Show for a moment that the update succeeded", async () => {
      await controllerManagementPage.initWithDeviceConfigurations({
        ...outdated,
        Current: "3.1.4",
        UpdateAvailable: false,
      })
      await mobiFlightPage.publishMessage({
        key: "FirmwareJobFinished",
        payload: {
          Serial: "SN-OVERHEAD",
          ControllerSerial: "SN-OVERHEAD",
          Step: "UpdateFirmware",
        },
      })
      const success = page.getByText("Successfully updated firmware")
      await expect(success).toBeVisible()
      await expect(note).toHaveCount(0)
      await expect(success).toHaveCount(0)
    })

    await test.step("Offer the update again after it failed", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(outdated, {
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: true,
      })
      await expect(note).toBeVisible()
      await expect(updateButton).toBeVisible()
    })

    await test.step("Show no note when the firmware is up to date", async () => {
      await controllerManagementPage.initWithDeviceConfigurations({
        ...outdated,
        Current: "3.1.4",
        UpdateAvailable: false,
      })
      await expect(page.getByText(/is outdated/)).toHaveCount(0)
      await expect(addButton).toBeEnabled()
      await expect(updateButton).toHaveCount(0)
    })
  })
})

test.describe("Device Configuration files", () => {
  test("Device configuration opens the devices of a file", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const openButton = page.getByRole("button", { name: "Open file" })
    const applyButton = page.getByRole("button", { name: "Apply changes" })
    const discardButton = page.getByRole("button", { name: "Discard changes" })
    const name = page.getByLabel("Name", { exact: true })
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const openCommands = async () =>
      (await mobiFlightPage.getTrackedCommands())?.map(({ payload }) => payload)
    const openCommand = {
      action: "openDeviceConfiguration",
      serial: "SN-OVERHEAD",
    }
    const openFileFor = (serial: string) =>
      mobiFlightPage.publishMessage({
        key: "DeviceConfigurationOpened",
        payload: {
          Serial: serial,
          DeviceConfiguration: {
            ModuleType: "MobiFlight Mega",
            ModuleName: "Backup",
            Items: [
              { Type: "Output", Name: "Beacon", Pin: "2" },
              { Type: "Button", Name: "Strobe", Pin: "3" },
            ],
          },
        },
      })

    await test.step("Ask the backend for a file", async () => {
      await openButton.click()
      await expect.poll(openCommands).toEqual([openCommand])
    })

    await test.step("Show the overlay while the file dialog is open", async () => {
      const overlay = page.getByTestId("loader-overlay")
      await mobiFlightPage.publishMessage({
        key: "OverlayState",
        payload: { Visible: true },
      })
      await expect(overlay).toBeVisible()
      await expect(page.getByText("Opening dialog")).toBeVisible()
      await mobiFlightPage.publishMessage({
        key: "OverlayState",
        payload: { Visible: false },
      })
      await expect(overlay).toHaveCount(0)
    })

    await test.step("Ignore a file for another controller", async () => {
      await openFileFor("SN-RADIO")
      await expect(rows).toHaveCount(6)
    })

    await test.step("Show the devices of the file as changes", async () => {
      await page.getByRole("button", { name: "Gear down LED" }).click()
      await openFileFor("SN-OVERHEAD")
      await expect(rows).toHaveText([/^Beacon.*2$/, /^Strobe.*3$/])
      await expect(name).toHaveValue("Beacon")
      await expect(applyButton).toBeVisible()
    })

    await test.step("Ask before another file replaces the changes", async () => {
      await openButton.click()
      const dialog = page.getByRole("dialog")
      await dialog.getByRole("button", { name: "Keep editing" }).click()
      await expect(dialog).toHaveCount(0)

      await openButton.click()
      await dialog.getByRole("button", { name: "Discard changes" }).click()
      await expect(dialog).toHaveCount(0)
      // only this time, not when the user keeps editing
      await expect.poll(openCommands).toEqual([openCommand, openCommand])
      // the user can still cancel the file dialog
      await expect(rows).toHaveCount(2)
    })

    await test.step("Go back to the devices of the controller", async () => {
      await discardButton.click()
      await expect(rows).toHaveCount(6)
      await expect(applyButton).toHaveCount(0)
    })

    await test.step("Show why opening failed", async () => {
      await mobiFlightPage.publishMessage({
        key: "Notification",
        payload: {
          Event: "DeviceConfigurationOpenFailed",
          Context: { FileName: "Backup.mfmc", ErrorMessage: "Invalid file" },
        },
      })
      await expect(
        page.getByText("We couldn’t open Backup.mfmc: Invalid file"),
      ).toBeVisible()
    })

    await test.step("Offer it only when the devices can be changed", async () => {
      await controllerManagementPage.initWithDeviceConfigurations({
        Current: "2.5.1",
        Latest: "3.1.4",
        UpdateAvailable: true,
        CanResetBoard: true,
      })
      await expect(openButton).toBeDisabled()
      await expect(
        page.getByRole("button", { name: "Save to file" }),
      ).toBeEnabled()
    })
  })

  test("Device configuration asks before it opens a file for another board type", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const applyButton = page.getByRole("button", { name: "Apply changes" })
    const dialog = page.getByRole("dialog")
    const rows = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
    const openFileWithType = (boardType: string) =>
      mobiFlightPage.publishMessage({
        key: "DeviceConfigurationOpened",
        payload: {
          Serial: "SN-OVERHEAD",
          DeviceConfiguration: {
            ModuleType: boardType,
            ModuleName: "Backup",
            Items: [{ Type: "Output", Name: "Beacon", Pin: "2" }],
          },
        },
      })
    await expect(rows).toHaveCount(6)

    await test.step("Keep the current devices", async () => {
      await openFileWithType("MobiFlight Uno")
      await expect(dialog).toContainText(
        "This file was made for a MobiFlight Uno, but your controller is a MobiFlight Mega.",
      )
      await dialog.getByRole("button", { name: "Keep current devices" }).click()
      await expect(dialog).toHaveCount(0)
      await expect(rows).toHaveCount(6)
      await expect(applyButton).toHaveCount(0)
    })

    await test.step("Open the file anyway", async () => {
      await openFileWithType("MobiFlight Uno")
      await dialog.getByRole("button", { name: "Open anyway" }).click()
      await expect(dialog).toHaveCount(0)
      await expect(rows).toHaveText([/^Beacon.*2$/])
      await expect(applyButton).toBeVisible()
    })

    await test.step("Ask for an old file without a board type too", async () => {
      await openFileWithType("")
      await expect(dialog).toContainText(
        "This file is from an older MobiFlight version",
      )
    })
  })

  test("Device configuration saves the devices to a file", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const saveButton = page.getByRole("button", { name: "Save to file" })
    const applyButton = page.getByRole("button", { name: "Apply changes" })

    await test.step("Save all devices, with the changes that aren't applied yet", async () => {
      await changeName(page, "Battery 1")
      await saveButton.click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        action: "saveDeviceConfiguration",
        serial: "SN-OVERHEAD",
        devices: [{ Name: "Battery 1", Pin: "22" }, {}, {}, {}, {}, {}],
      })
      // the controller still has the old name
      await expect(applyButton).toBeVisible()
    })

    await test.step("Show the file it was saved to", async () => {
      await mobiFlightPage.publishMessage({
        key: "Notification",
        payload: {
          Event: "DeviceConfigurationSaved",
          Context: { FileName: "Overhead Panel.mfmc" },
        },
      })
      await expect(
        page.getByText(
          "We saved the device configuration to Overhead Panel.mfmc.",
        ),
      ).toBeVisible()
    })

    await test.step("Show why saving failed", async () => {
      await mobiFlightPage.publishMessage({
        key: "Notification",
        payload: {
          Event: "DeviceConfigurationSaveFailed",
          Context: {
            FileName: "Overhead Panel.mfmc",
            ErrorMessage: "Access denied",
          },
        },
      })
      await expect(page.getByText(/Access denied/)).toBeVisible()
    })

    await test.step("Wait while a firmware job runs", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(
        undefined,
        uploadJob,
      )
      await expect(saveButton).toBeDisabled()
    })
  })
})

test.describe("Device Configuration input test", () => {
  test("Device configuration shows the last event of an input in its form", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const testPanel = page.getByRole("region", { name: "Test", exact: true })

    await test.step("Explain how to test an input", async () => {
      await expect(testPanel).toContainText(
        "Press or turn the device to see its events here.",
      )
    })

    await test.step("Show the event", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-OVERHEAD",
        "Battery master",
        "Button",
        "PRESS",
        0,
      )
      await expect(testPanel).toContainText("Press")
      await expect(testPanel).not.toContainText("to see its events")
    })

    await test.step("Upload all changes to test a changed input", async () => {
      await mobiFlightPage.trackCommand("CommandControllerAction")
      await changeName(page, "Battery")
      await testPanel.getByRole("button", { name: "Apply and test" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        action: "uploadDeviceConfiguration",
        serial: "SN-OVERHEAD",
        devices: [{ Name: "Battery" }, {}, {}, {}, {}, {}],
      })
    })

    await test.step("Wait while the upload runs", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(
        undefined,
        uploadJob,
      )
      await expect(
        testPanel.getByRole("button", { name: "Apply and test" }),
      ).toBeDisabled()
    })

    await test.step("Wait for events after the upload", async () => {
      await controllerManagementPage.finishDeviceConfigurationUpload()
      await expect(
        testPanel.getByRole("button", { name: "Apply and test" }),
      ).toHaveCount(0)
    })
  })
})

test.describe("Device Configuration output test", () => {
  test("Device configuration tests an output with an editable value", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await mobiFlightPage.trackCommand("CommandConfigContextMenu")
    await page.getByRole("link", { name: "Edit device configuration" }).click()

    const testPanel = page.getByRole("region", { name: "Test", exact: true })
    const value = testPanel.getByLabel("Value")
    const lastTest = async () =>
      (
        (
          await mobiFlightPage.getTrackedCommands()
        )?.pop() as CommandConfigContextMenu
      )?.payload

    await test.step("Suggest a value and test the output with it", async () => {
      await page.getByRole("button", { name: "Gear down LED" }).click()
      await expect(value).toHaveValue("255")
      await testPanel.getByRole("button", { name: "Test" }).click()
      await expect(
        testPanel.getByRole("button", { name: "Stop" }),
      ).toBeVisible()
      const { action, item } = await lastTest()
      expect(action).toBe("testStart")
      expect(item.TestValue?.Float64).toBe(255)
      expect(item.Device).toMatchObject({ Pin: "Gear down LED", PwmMode: true })
    })

    await test.step("Show a new value at once", async () => {
      await value.fill("100")
      await value.blur()
      await expect
        .poll(async () => (await lastTest()).item.TestValue?.Float64)
        .toBe(100)
      expect((await lastTest()).action).toBe("testStart")
    })

    await test.step("Stop the test", async () => {
      await testPanel.getByRole("button", { name: "Stop" }).click()
      await expect(
        testPanel.getByRole("button", { name: "Test" }),
      ).toBeVisible()
      expect((await lastTest()).action).toBe("testStop")
    })

    await test.step("Suggest a text for a display", async () => {
      await page.getByRole("button", { name: "Altimeter display" }).click()
      await expect(value).toHaveValue("1234567890")
      await value.fill("QNH 1013")
      await testPanel.getByRole("button", { name: "Test" }).click()
      await expect
        .poll(async () => (await lastTest()).item.TestValue?.String)
        .toBe("QNH 1013")
    })

    await test.step("Stop the test when another device is selected", async () => {
      await page.getByRole("button", { name: "Gear down LED" }).click()
      await expect(value).toHaveValue("255")
      const { action, item } = await lastTest()
      expect(action).toBe("testStop")
      expect(item.Device?.Name).toBe("Altimeter display")
    })

    await test.step("Stop the test when a setting changes", async () => {
      await testPanel.getByRole("button", { name: "Test" }).click()
      await expect(
        testPanel.getByRole("button", { name: "Stop" }),
      ).toBeVisible()
      await page.getByLabel("Pin", { exact: true }).click()
      await page.getByRole("option", { name: "23" }).click()
      await expect(
        testPanel.getByRole("button", { name: "Apply and test" }),
      ).toBeVisible()
      expect((await lastTest()).action).toBe("testStop")
    })
  })

  test("Device configuration uploads the changes before it tests an output", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDeviceConfigurations()
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    await mobiFlightPage.trackCommand("CommandConfigContextMenu")

    const testPanel = page.getByRole("region", { name: "Test", exact: true })
    const value = testPanel.getByLabel("Value")
    const applyAndTestButton = testPanel.getByRole("button", {
      name: "Apply and test",
    })
    const changePin = async (pin: string) => {
      await page.getByLabel("Pin", { exact: true }).click()
      await page.getByRole("option", { name: pin }).click()
    }

    await test.step("Upload all changes, without a test yet", async () => {
      await page.getByRole("button", { name: "Gear down LED" }).click()
      await changePin("23")
      await value.fill("100")
      await applyAndTestButton.click()
      const commands = await mobiFlightPage.getTrackedCommands()
      expect(commands).toHaveLength(1)
      expect(commands?.[0].payload).toMatchObject({
        action: "uploadDeviceConfiguration",
        devices: [{}, {}, { Name: "Gear down LED", Pin: "23" }, {}, {}, {}],
      })
    })

    await test.step("Keep the value while the upload runs", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(
        undefined,
        uploadJob,
      )
      await expect(applyAndTestButton).toBeDisabled()
      await expect(value).toBeDisabled()
      await expect(value).toHaveValue("100")
    })

    await test.step("Start no test when the upload fails", async () => {
      await controllerManagementPage.initWithDeviceConfigurations(undefined, {
        ...uploadJob,
        Failed: true,
      })
      await expect(applyAndTestButton).toBeEnabled()
      expect(await mobiFlightPage.getTrackedCommands()).toHaveLength(1)
    })

    await test.step("Test the output with the value once the upload succeeds", async () => {
      await applyAndTestButton.click()
      await controllerManagementPage.finishDeviceConfigurationUpload()
      await expect(
        testPanel.getByRole("button", { name: "Stop" }),
      ).toBeVisible()
      const commands = await mobiFlightPage.getTrackedCommands()
      expect(commands).toHaveLength(3)
      const { payload } = commands?.[2] as CommandConfigContextMenu
      expect(payload.action).toBe("testStart")
      expect(payload.item.TestValue?.Float64).toBe(100)
      expect(payload.item.Device).toMatchObject({ Pin: "Gear down LED" })
    })

    await test.step("Start no test when the changes are applied without it", async () => {
      await testPanel.getByRole("button", { name: "Stop" }).click()
      await changePin("23")
      await page.getByRole("button", { name: "Apply changes" }).click()
      await controllerManagementPage.finishDeviceConfigurationUpload()
      await expect(
        testPanel.getByRole("button", { name: "Test", exact: true }),
      ).toBeVisible()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toMatchObject({
        action: "uploadDeviceConfiguration",
      })
    })
  })

  test("Device configuration tests every output type with its suggested value", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithOutputControllers(undefined, {
      Current: "3.1.4",
      Latest: "3.1.4",
      UpdateAvailable: false,
      CanResetBoard: true,
    })
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await mobiFlightPage.trackCommand("CommandConfigContextMenu")
    await page.getByRole("link", { name: "Edit device configuration" }).click()
    const devices = page.getByRole("list", { name: "Devices" })
    const testPanel = page.getByRole("region", { name: "Test", exact: true })

    const outputs = [
      {
        name: "Beacon",
        value: "255",
        // its pin has no PWM
        device: { Type: "Output", Pin: "Beacon", PwmMode: false },
      },
      {
        name: "Altitude",
        value: "1234567890",
        // the first module
        device: { Type: "LedModule", DisplayLedAddress: "Altitude:1" },
      },
      {
        name: "Radio LCD",
        value: "1234567890",
        device: { Type: "LcdDisplay", Address: "Radio LCD" },
      },
      {
        name: "Flaps",
        value: "255",
        device: { Type: "Servo", Address: "Flaps" },
      },
      {
        name: "Gauge",
        value: "500",
        device: { Type: "Stepper", Address: "Gauge", OutputRev: 2040 },
      },
      {
        name: "Warnings",
        value: "1",
        // all outputs at once
        device: {
          Type: "ShiftRegister",
          Address: "Warnings",
          Pin: "Output 0|Output 1|Output 2|Output 3|Output 4|Output 5|Output 6|Output 7",
        },
      },
      {
        name: "GNC255",
        value: "1",
        device: { Type: "CustomDevice", CustomName: "GNC255", MessageType: 1 },
      },
    ]

    for (const { name, value, device } of outputs) {
      await test.step(`Test the ${device.Type}`, async () => {
        await devices.getByRole("button", { name }).click()
        await expect(testPanel.getByLabel("Value")).toHaveValue(value)
        await testPanel.getByRole("button", { name: "Test" }).click()
        await expect(
          testPanel.getByRole("button", { name: "Stop" }),
        ).toBeVisible()
        const command = (
          await mobiFlightPage.getTrackedCommands()
        )?.pop() as CommandConfigContextMenu
        expect(command.payload.action).toBe("testStart")
        expect(command.payload.item.TestValue?.Float64).toBe(Number(value))
        expect(command.payload.item.Device).toMatchObject(device)
      })
    }
  })
})

test.describe("Verify Error Boundary", () => {
  test("Verify Error Boundary device test panel", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "device-test-panel",
      "/SN-OVERHEAD/config/0",
    )
    await controllerManagementPage.initWithDeviceConfigurations()

    // the settings stay usable
    await expect(page.getByLabel("Name", { exact: true })).toHaveValue(
      "Battery master",
    )
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Verify Error Boundary device configuration editor", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "device-configuration-editor",
      "/SN-GLARE/config",
    )

    await expect(page.getByTestId("device-configuration-editor")).toHaveCount(0)
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Verify Error Boundary add device drawer", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "add-device-drawer",
      "/SN-GLARE/config",
    )

    // the device configuration stays usable
    await expect(page.getByTestId("device-configuration-editor")).toBeVisible()
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Verify Error Boundary device form", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "device-form",
      "/SN-OVERHEAD/config/0",
    )
    await controllerManagementPage.initWithDeviceConfigurations()

    // the device list stays usable
    await expect(page.getByRole("list", { name: "Devices" })).toBeVisible()
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")

    // another device shows its form again
    await page.getByRole("button", { name: "Heading knob" }).click()
    await expect(errorFallback).toHaveCount(0)
    await expect(page.getByLabel("Name", { exact: true })).toHaveValue(
      "Heading knob",
    )
  })
})
