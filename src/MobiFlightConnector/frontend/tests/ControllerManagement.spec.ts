import { test, expect } from "./fixtures"
import {
  CommandConfigContextMenu,
  CommandProjectToolbar,
  CommandRemoveController,
  CommandWatchController,
} from "@/types/commands"
import {
  CustomDeviceConfig,
  OutputConfig,
  ShiftRegisterConfig,
} from "@/types/config"
import { FirmwareJob } from "@/types/controller"

test.describe("Controller Management", () => {
  test("Controller Management - Lists connected controllers sorted by name with their type", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.mobiFlightPage.initWithConnectedControllers()

    await test.step("Show headline and tagline", async () => {
      await expect(
        page.getByRole("heading", { name: "Controller Management" }),
      ).toBeVisible()
      await expect(
        page.getByText("Manage all controllers connected to MobiFlight."),
      ).toBeVisible()
    })

    await test.step("List every controller sorted by name", async () => {
      await expect(controllerManagementPage.getControllerItems()).toHaveText([
        /Alpha Flight Controls Lite/,
        /Bravo Throttle Quadrant/,
        /MFG Crosswind V2\/3/,
        /miniCOCKPIT miniFCU/,
        /Octavi/,
        /ProtoBoard-v2/,
        /Throttle B/,
      ])
    })

    await test.step("Show the controller type of each controller", async () => {
      const items = controllerManagementPage.getControllerItems()
      await expect(
        items.filter({ hasText: "Alpha Flight Controls Lite" }),
      ).toContainText("HID controller")
      await expect(items.filter({ hasText: "ProtoBoard-v2" })).toContainText(
        "MobiFlight",
      )
      await expect(items.filter({ hasText: "Throttle B" })).toContainText(
        "Arcaze",
      )
    })
  })

  test("Controller Management - Filter controllers by name", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.mobiFlightPage.initWithConnectedControllers()

    const searchInput = page.getByRole("textbox", {
      name: "Search controllers...",
    })
    const items = controllerManagementPage.getControllerItems()

    await test.step("Matching is case-insensitive and partial", async () => {
      await searchInput.fill("throttle")
      await expect(items).toHaveText([/Bravo Throttle Quadrant/, /Throttle B/])
    })

    await test.step("Show a hint when nothing matches", async () => {
      await searchInput.fill("does not exist")
      await expect(items).toHaveCount(0)
      await expect(
        page.getByText("No controllers match your filter."),
      ).toBeVisible()
    })

    await test.step("Clearing the search shows all controllers", async () => {
      await searchInput.fill("")
      await expect(items).toHaveCount(7)
    })
  })

  test("Controller Management - Filter controllers by type", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.mobiFlightPage.initWithConnectedControllers()

    const items = controllerManagementPage.getControllerItems()
    const filterButton = (name: string) =>
      page.getByRole("button", { name, exact: true })

    await test.step("All is active by default", async () => {
      await expect(filterButton("All")).toHaveAttribute("aria-pressed", "true")
      await expect(items).toHaveCount(7)
    })

    await test.step("Types without controllers are disabled", async () => {
      await expect(filterButton("MIDI")).toBeDisabled()
    })

    await test.step("Show only MobiFlight controllers", async () => {
      await filterButton("MobiFlight").click()
      await expect(items).toHaveText([/miniCOCKPIT miniFCU/, /ProtoBoard-v2/])
    })

    await test.step("Show only HID controllers", async () => {
      await filterButton("HID").click()
      await expect(items).toHaveCount(4)
      await expect(items.filter({ hasText: "ProtoBoard-v2" })).toHaveCount(0)
    })

    await test.step("Combine type filter with search", async () => {
      await page
        .getByRole("textbox", { name: "Search controllers..." })
        .fill("throttle")
      await expect(items).toHaveText([/Bravo Throttle Quadrant/])
    })
  })

  test("Controller Management - Main menu opens the page and back returns", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    await test.step("Open the page via Extras menu", async () => {
      await page
        .getByRole("menubar")
        .getByRole("menuitem", { name: "Extras" })
        .click()
      await page
        .getByRole("menuitem", { name: "Controller Management", exact: true })
        .click()

      await expect(page).toHaveURL(/\/controllers$/)
      await expect(
        page.getByRole("heading", { name: "Controller Management" }),
      ).toBeVisible()
    })

    await test.step("Go back to the previous page", async () => {
      await page.getByRole("button", { name: "Go back" }).click()
      await expect(page).toHaveURL(/\/config$/)
    })
  })

  test("Controller Management - Classic settings button opens the legacy dialog", async ({
    controllerManagementPage,
    page,
  }) => {
    const mobiFlightPage = controllerManagementPage.mobiFlightPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandMainMenu")

    await page
      .getByRole("button", { name: "Open classic controller settings" })
      .click()

    const trackedCommands = await mobiFlightPage.getTrackedCommands()
    const lastCommand = trackedCommands?.pop()
    expect(lastCommand?.key).toBe("CommandMainMenu")
    expect(lastCommand?.payload.action).toBe("extras.serials")
  })

  test("Controller Management - Support switches reflect and update settings", async ({
    controllerManagementPage,
    page,
  }) => {
    const mobiFlightPage = controllerManagementPage.mobiFlightPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.sendSettings({
      EnableJoystickSupport: true,
      EnableMidiSupport: false,
    })
    await mobiFlightPage.trackCommand("CommandUpdateSettings")

    const hidSwitch = page.getByRole("switch", {
      name: "HID controller support",
    })
    const midiSwitch = page.getByRole("switch", {
      name: "MIDI controller support",
    })

    await test.step("Show the current settings", async () => {
      await expect(hidSwitch).toBeChecked()
      await expect(midiSwitch).not.toBeChecked()
    })

    await test.step("Turn off HID controller support", async () => {
      await hidSwitch.click()
      await expect(hidSwitch).not.toBeChecked()

      const lastCommand = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(lastCommand?.key).toBe("CommandUpdateSettings")
      expect(lastCommand?.payload.Settings.EnableJoystickSupport).toBe(false)
      expect(lastCommand?.payload.Settings.EnableMidiSupport).toBe(false)
    })

    await test.step("Turn on MIDI controller support", async () => {
      await midiSwitch.click()
      await expect(midiSwitch).toBeChecked()

      const lastCommand = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(lastCommand?.payload.Settings.EnableJoystickSupport).toBe(false)
      expect(lastCommand?.payload.Settings.EnableMidiSupport).toBe(true)
    })
  })

  test("Controller Management - Show the connection status of every controller", async ({
    controllerManagementPage,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()

    const items = controllerManagementPage.getControllerItems()
    await expect(items).toHaveCount(13)

    await test.step("Detected controllers show their status", async () => {
      const regular = items.filter({ hasText: "ProtoBoard-v2" })
      await expect(regular).toContainText("Detected")
    })

    await test.step("Disabled controllers are still detected", async () => {
      const disabled = items.filter({ hasText: "BU0836 Interface" })
      await expect(disabled).toContainText("Detected")
      await expect(disabled).not.toContainText("Disabled")
    })

    await test.step("Mark a disconnected controller", async () => {
      const disconnected = items.filter({ hasText: "X-TOUCH MINI" })
      await expect(disconnected).toContainText("Disconnected")
      await expect(disconnected).not.toContainText("Detected")
    })

    await test.step("Show serial ports without MobiFlight firmware with their port", async () => {
      const compatible = items.filter({ hasText: "Arduino Mega 2560" })
      await expect(compatible).toContainText("COM3")
      await expect(compatible).toContainText("Compatible controller")
      await expect(compatible).toContainText("Detected")

      const ignored = items.filter({ hasText: "Arduino Pro Micro" })
      await expect(ignored).toContainText("COM7")
      await expect(ignored).toContainText("Detected")
    })

    await test.step("Show the logo of the microcontroller board for serial ports without MobiFlight firmware", async () => {
      const compatible = items.filter({ hasText: "Arduino Mega 2560" })
      await expect(
        compatible.getByTestId("controller-icon").getByRole("img"),
      ).toHaveAttribute("src", "/controller/board/arduino.png")
    })

    await test.step("Mark serial ports that MobiFlight can't use right now", async () => {
      const busy = items.filter({ hasText: "Arduino Nano" })
      await expect(busy).toContainText("COM9")
      await expect(busy).toContainText("In use")
      await expect(
        busy.getByRole("switch", { name: "Enable Arduino Nano" }),
      ).toBeChecked()

      const notResponding = items.filter({ hasText: "Arduino Uno" })
      await expect(notResponding).toContainText("COM11")
      await expect(notResponding).toContainText("Not responding")
    })
  })

  test("Controller Management - Enable switch sends the new state per controller", async ({
    controllerManagementPage,
    page,
  }) => {
    const mobiFlightPage = controllerManagementPage.mobiFlightPage
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
    await mobiFlightPage.trackCommand("CommandUpdateControllerSettings")

    const enableSwitch = (name: string) =>
      page.getByRole("switch", { name: `Enable ${name}`, exact: true })
    // Commands arrive asynchronously, so poll until the expected one is there
    const lastCommand = async () =>
      (await mobiFlightPage.getTrackedCommands())?.pop()

    await test.step("Enable a disabled HID controller", async () => {
      await expect(enableSwitch("BU0836 Interface")).not.toBeChecked()
      await enableSwitch("BU0836 Interface").click()

      await expect.poll(lastCommand).toEqual({
        key: "CommandUpdateControllerSettings",
        payload: { Serial: "JS-disabled-1", Enabled: true },
      })
    })

    await test.step("Disable an enabled HID controller", async () => {
      await expect(enableSwitch("Alpha Flight Controls Lite")).toBeChecked()
      await enableSwitch("Alpha Flight Controls Lite").click()

      await expect
        .poll(async () => (await lastCommand())?.payload)
        .toEqual({
          Serial: "JS-c0875190-3b89-11ed-8007-444553540000",
          Enabled: false,
        })
    })

    await test.step("Disconnected MIDI controllers can be disabled too", async () => {
      await expect(enableSwitch("X-TOUCH MINI")).toBeChecked()
    })

    await test.step("Disable a MobiFlight controller", async () => {
      await expect(enableSwitch("ProtoBoard-v2")).toBeChecked()
      await enableSwitch("ProtoBoard-v2").click()

      await expect
        .poll(async () => (await lastCommand())?.payload)
        .toEqual({
          Serial: "SN-5FC-1CF",
          Enabled: false,
        })
    })

    await test.step("Enable an ignored port", async () => {
      await expect(enableSwitch("Arduino Pro Micro")).not.toBeChecked()
      await enableSwitch("Arduino Pro Micro").click()

      await expect
        .poll(async () => (await lastCommand())?.payload)
        .toEqual({
          Serial: "PORT-COM7",
          Enabled: true,
        })
    })

    await test.step("Arcaze controllers have no switch yet", async () => {
      await expect(enableSwitch("Throttle B")).toHaveCount(0)
    })
  })

  test("Controller Management - Disabled and disconnected controllers are not offered for configs", async ({
    configListPage,
    controllerManagementPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()

    await configListPage.mobiFlightPage.openControllerBindingsDialog()

    await expect(
      page
        .getByRole("dialog", { name: "Controller Bindings" })
        .getByText("7 Controllers connected to PC"),
    ).toBeVisible()
  })

  test("Controller Management - Details show meta info and devices of a controller", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.mobiFlightPage.initWithConnectedControllers()

    await test.step("Open the details next to the list", async () => {
      await page.getByRole("link", { name: "Bravo Throttle Quadrant" }).click()

      await expect(page).toHaveURL(/\/controllers\/JS-87654321$/)
      await expect(
        page.getByRole("heading", { name: "Bravo Throttle Quadrant" }),
      ).toBeVisible()
      await expect(
        page.getByRole("switch", { name: "Enable Bravo Throttle Quadrant" }),
      ).toHaveCount(2)
    })

    await test.step("Keep the list visible and mark the selected controller", async () => {
      const items = controllerManagementPage.getControllerItems()
      await expect(items).toHaveCount(7)
      await expect(
        items.filter({ hasText: "Bravo Throttle Quadrant" }),
      ).toHaveAttribute("aria-current", "true")
      await expect(
        items.filter({ hasText: "Alpha Flight Controls Lite" }),
      ).not.toHaveAttribute("aria-current")
    })

    await test.step("Show the meta info", async () => {
      const details = controllerManagementPage.getDetailsSection()
      await expect(details.getByRole("term")).toHaveText([
        "Type",
        "Serial",
        "Enabled",
        "Status",
      ])
      await expect(details.getByRole("definition")).toHaveText([
        "HID controller",
        "JS-87654321",
        "",
        "Detected",
      ])
      // long serials are cut off, the tooltip shows the whole serial
      await expect(details.getByTitle("JS-87654321")).toHaveText("JS-87654321")
      await expect(
        details.getByRole("switch", { name: "Enable Bravo Throttle Quadrant" }),
      ).toBeChecked()
    })

    await test.step("List the devices grouped by type, inputs first", async () => {
      await expect(
        controllerManagementPage.getDevicesSection().getByRole("heading", {
          level: 4,
        }),
      ).toHaveText(["Button (5)", "Output (1)", "LCD Display (1)"])
      await expect(
        controllerManagementPage.getDeviceList("Button").getByRole("listitem"),
      ).toHaveText([
        "Button 1",
        "Mode - ALT",
        "Button 12",
        "Button 2",
        "Button 11",
      ])
      await expect(
        controllerManagementPage
          .getDeviceList("LCD Display")
          .getByRole("listitem"),
      ).toContainText(["AP Display - HDG"])
    })

    await test.step("Switch to another controller", async () => {
      await page.getByRole("link", { name: "ProtoBoard-v2" }).click()

      await expect(page).toHaveURL(/\/controllers\/SN-5FC-1CF$/)
      await expect(
        page.getByRole("heading", { name: "ProtoBoard-v2" }),
      ).toBeVisible()
    })

    await test.step("Close the details", async () => {
      await page.getByRole("button", { name: "Close" }).click()

      await expect(page).toHaveURL(/\/controllers$/)
      await expect(controllerManagementPage.getDetailsSection()).toHaveCount(0)
      await expect(controllerManagementPage.getControllerItems()).toHaveCount(7)
    })
  })

  test("Controller Management - Details list the pins of every output shift register as outputs", async ({
    controllerManagementPage,
  }) => {
    await controllerManagementPage.gotoDetailsPage("SN-ANNUNCIATOR")
    await controllerManagementPage.initWithOutputShiftRegisterController()

    await test.step("Show one section per shift register, after the outputs", async () => {
      await expect(
        controllerManagementPage.getDevicesSection().getByRole("heading", {
          level: 4,
        }),
      ).toHaveText([
        "Output (1)",
        'Output Shift Register "Annunciators" (16)',
        'Output Shift Register "Warnings" (8)',
      ])
    })

    await test.step("List the pins with the names the output config uses", async () => {
      await expect(
        controllerManagementPage
          .getDeviceList('Output Shift Register "Warnings"')
          .getByRole("listitem"),
      ).toContainText([
        "Output 0",
        "Output 1",
        "Output 2",
        "Output 3",
        "Output 4",
        "Output 5",
        "Output 6",
        "Output 7",
      ])
    })
  })

  test("Controller Management - Details watch the input events of the selected controller", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandWatchController")
    await controllerManagementPage.initWithInputControllers()

    const lastWatchedSerial = async () =>
      (
        (
          await mobiFlightPage.getTrackedCommands()
        )?.pop() as CommandWatchController
      )?.payload.serial

    await test.step("Watch the controller when its details open", async () => {
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await expect.poll(lastWatchedSerial).toBe("SN-RADIO")
    })

    await test.step("Watch the other controller when switching", async () => {
      await page.getByRole("link", { name: "Yoke" }).click()
      await expect.poll(lastWatchedSerial).toBe("JS-YOKE")
    })

    await test.step("Stop watching when the details close", async () => {
      await page.getByRole("button", { name: "Close" }).click()
      await expect.poll(lastWatchedSerial).toBe("")
    })
  })

  test("Controller Management - Details show the last event of buttons and encoders", async ({
    controllerManagementPage,
  }) => {
    await controllerManagementPage.gotoDetailsPage("SN-RADIO")
    await controllerManagementPage.initWithInputControllers()

    const button = controllerManagementPage.getDeviceItem("Button", "Swap")
    const encoder = controllerManagementPage.getDeviceItem(
      "Encoder",
      "COM1 Freq",
    )

    await test.step("Light up a pressed button with its event", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-RADIO",
        "Swap",
        "Button",
        "PRESS",
        0,
      )
      await expect(button).toHaveAttribute("data-active", "true")
      await expect(button).toContainText("Press")
    })

    await test.step("Keep the last event after the highlight ends", async () => {
      await expect(button).not.toHaveAttribute("data-active")
      await expect(button).toContainText("Press")
    })

    await test.step("Show the event of a turned encoder", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-RADIO",
        "COM1 Freq",
        "Encoder",
        "LEFT_FAST",
        1,
      )
      await expect(encoder).toContainText("Left fast")
    })

    await test.step("Ignore events of other controllers", async () => {
      await controllerManagementPage.publishInputEvent(
        "JS-YOKE",
        "Swap",
        "Button",
        "RELEASE",
        1,
      )
      await controllerManagementPage.publishInputEvent(
        "SN-RADIO",
        "COM1 Freq",
        "Encoder",
        "RIGHT",
        2,
      )
      await expect(encoder).toContainText("Right")
      await expect(button).toContainText("Press")
      await expect(button).not.toContainText("Release")
    })
  })

  test("Controller Management - Details show the position of analog inputs as a bar", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoDetailsPage("SN-RADIO")
    await controllerManagementPage.initWithInputControllers()

    await test.step("Show the middle position before the first move", async () => {
      await expect(
        page.getByRole("progressbar", { name: "Volume" }),
      ).toHaveAttribute("aria-valuenow", "50")
    })

    await test.step("Fill the bar of a MobiFlight analog input at 1023", async () => {
      await controllerManagementPage.publishInputEvent(
        "SN-RADIO",
        "Volume",
        "AnalogInput",
        null,
        1023,
      )
      await expect(
        page.getByRole("progressbar", { name: "Volume" }),
      ).toHaveAttribute("aria-valuenow", "100")
    })

    await test.step("Use the full range of a HID controller axis", async () => {
      await page.getByRole("link", { name: "Yoke" }).click()
      await expect(page.getByRole("heading", { name: "Yoke" })).toBeVisible()
      const axis = page.getByRole("progressbar", { name: "Axis X" })

      await controllerManagementPage.publishInputEvent(
        "JS-YOKE",
        "Axis X",
        "AnalogInput",
        null,
        65535,
      )
      await expect(axis).toHaveAttribute("aria-valuenow", "100")

      await controllerManagementPage.publishInputEvent(
        "JS-YOKE",
        "Axis X",
        "AnalogInput",
        null,
        0,
      )
      await expect(axis).toHaveAttribute("aria-valuenow", "0")
    })
  })

  test("Controller Management - Details test every output with a test value per device type", async ({
    controllerManagementPage,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoDetailsPage("SN-OVERHEAD")
    await mobiFlightPage.trackCommand("CommandConfigContextMenu")
    await controllerManagementPage.initWithOutputControllers()

    const lastTestCommand = async () =>
      (
        (
          await mobiFlightPage.getTrackedCommands()
        )?.pop() as CommandConfigContextMenu
      )?.payload

    const outputs = [
      { typeLabel: "Output", device: "Beacon", type: "Output", value: 255 },
      {
        typeLabel: "7-Segment Display",
        device: "Altitude:1",
        type: "LedModule",
        value: "1234567890",
      },
      {
        typeLabel: "LCD Display",
        device: "Radio LCD",
        type: "LcdDisplay",
        value: "1234567890",
      },
      { typeLabel: "Servo", device: "Flaps", type: "Servo", value: 255 },
      { typeLabel: "Stepper", device: "Gauge", type: "Stepper", value: 500 },
      {
        typeLabel: 'Output Shift Register "Warnings"',
        device: "Output 3",
        type: "ShiftRegister",
        value: 1,
      },
      {
        typeLabel: "Custom Device",
        device: "GNC255",
        type: "CustomDevice",
        value: 1,
      },
    ]

    for (const { typeLabel, device, type, value } of outputs) {
      await test.step(`Test the ${type} with its test value`, async () => {
        await controllerManagementPage
          .getDeviceItem(typeLabel, device)
          .getByRole("button", { name: "Test" })
          .click()
        const payload = await lastTestCommand()
        expect(payload.action).toBe("testStart")
        expect(payload.item.Controller?.Serial).toBe("SN-OVERHEAD")
        expect(payload.item.Device?.Type).toBe(type)
        const testValue = payload.item.TestValue
        expect(
          typeof value === "string" ? testValue?.String : testValue?.Float64,
        ).toBe(value)
      })
    }

    await test.step("Test the clicked pin of an output shift register", async () => {
      await controllerManagementPage
        .getDeviceItem('Output Shift Register "Warnings"', "Output 3")
        .getByRole("button", { name: "Test" })
        .click()
      const device = (await lastTestCommand()).item
        .Device as ShiftRegisterConfig
      expect(device.Address).toBe("Warnings")
      expect(device.Pin).toBe("Output 3")
    })

    await test.step("Send the first message of a custom device", async () => {
      await controllerManagementPage
        .getDeviceItem("Custom Device", "GNC255")
        .getByRole("button", { name: "Test" })
        .click()
      const device = (await lastTestCommand()).item.Device as CustomDeviceConfig
      expect(device.CustomName).toBe("GNC255")
      expect(device.MessageType).toBe(1)
    })

    await test.step("Offer no test for inputs", async () => {
      await controllerManagementPage.gotoDetailsPage("SN-RADIO")
      await controllerManagementPage.initWithInputControllers()
      await expect(
        controllerManagementPage.getDeviceItem("Button", "Swap"),
      ).toBeVisible()
      await expect(
        controllerManagementPage
          .getDevicesSection()
          .getByRole("button", { name: "Test" }),
      ).toHaveCount(0)
    })
  })

  test("Controller Management - Details stop the device test", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandConfigContextMenu")
    await controllerManagementPage.initWithOutputControllers()
    await page.getByRole("link", { name: "Overhead Panel" }).click()

    const beacon = controllerManagementPage.getDeviceItem("Output", "Beacon")
    const lastTestCommand = async () =>
      (
        (
          await mobiFlightPage.getTrackedCommands()
        )?.pop() as CommandConfigContextMenu
      )?.payload
    const lastTestAction = async () => {
      const payload = await lastTestCommand()
      return `${payload?.action} ${payload?.item.Name}`
    }

    await test.step("Turn the test button into a stop button while testing", async () => {
      await beacon.getByRole("button", { name: "Test" }).click()
      await expect(beacon).toHaveAttribute("data-testing", "true")
      await beacon.getByRole("button", { name: "Stop" }).click()
      await expect(beacon).not.toHaveAttribute("data-testing")
      await expect.poll(lastTestAction).toBe("testStop Beacon")
    })

    await test.step("Test only one device at a time", async () => {
      await beacon.getByRole("button", { name: "Test" }).click()
      await controllerManagementPage
        .getDeviceItem("Servo", "Flaps")
        .getByRole("button", { name: "Test" })
        .click()
      await expect(beacon).not.toHaveAttribute("data-testing")
      await expect(
        controllerManagementPage.getDeviceItem("Servo", "Flaps"),
      ).toHaveAttribute("data-testing", "true")
    })

    await test.step("Stop the test when switching to another controller", async () => {
      await page.getByRole("link", { name: "Throttle" }).click()
      await expect.poll(lastTestAction).toBe("testStop Flaps")
    })

    await test.step("Test an output of a HID controller", async () => {
      await controllerManagementPage
        .getDeviceItem("Output", "Gear LED")
        .getByRole("button", { name: "Test" })
        .click()
      await expect.poll(lastTestAction).toBe("testStart Gear LED")
      const payload = await lastTestCommand()
      expect(payload.item.Controller?.Serial).toBe("JS-THROTTLE")
      expect((payload.item.Device as OutputConfig).Pin).toBe("Gear LED")
    })

    await test.step("Stop the test when the details close", async () => {
      await page.getByRole("button", { name: "Close" }).click()
      await expect.poll(lastTestAction).toBe("testStop Gear LED")
    })
  })

  test("Controller Management - Details stop a running project before a device test", async ({
    controllerManagementPage,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoDetailsPage("SN-OVERHEAD")
    await mobiFlightPage.trackCommand("CommandProjectToolbar")
    await controllerManagementPage.initWithOutputControllers()
    const testButton = controllerManagementPage
      .getDeviceItem("Output", "Beacon")
      .getByRole("button", { name: "Test" })
    const stopCommands = async () =>
      ((await mobiFlightPage.getTrackedCommands()) ?? []).filter(
        (command: CommandProjectToolbar) => command.payload.action === "stop",
      )

    await test.step("Leave a stopped project alone", async () => {
      await testButton.click()
      expect(await stopCommands()).toHaveLength(0)
      await controllerManagementPage
        .getDeviceItem("Output", "Beacon")
        .getByRole("button", { name: "Stop" })
        .click()
    })

    await test.step("Stop a running project and tell the user", async () => {
      await controllerManagementPage.updateExecutionState(true, false)
      await testButton.click()
      expect(await stopCommands()).toHaveLength(1)
      await expect(
        mobiFlightPage.page.getByText("Project stopped"),
      ).toBeVisible()
      await expect(
        mobiFlightPage.page.getByText(
          'We stopped project execution so you can test the device. Hit "Run" again when you are ready.',
        ),
      ).toBeVisible()
    })

    await test.step("Stop the test mode of a project as well", async () => {
      await controllerManagementPage
        .getDeviceItem("Output", "Beacon")
        .getByRole("button", { name: "Stop" })
        .click()
      await controllerManagementPage.updateExecutionState(false, true)
      await testButton.click()
      expect(await stopCommands()).toHaveLength(2)
    })
  })

  test("Controller Management - Details of a disconnected controller show a hint instead of devices", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoDetailsPage("MI-disconnected-1")
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()

    await expect(
      page.getByRole("heading", { name: "X-TOUCH MINI" }),
    ).toBeVisible()
    await expect(
      controllerManagementPage.getDetailsSection().getByRole("definition"),
    ).toContainText(["MIDI controller", "Disconnected"])
    await expect(
      controllerManagementPage
        .getDevicesSection()
        .getByText("Connect the controller to see its devices."),
    ).toBeVisible()
  })

  test("Controller Management - Details show the firmware of MobiFlight controllers", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithOutputControllers()
    const details = controllerManagementPage.getDetailsSection()

    await test.step("Show the version and an available update", async () => {
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await expect(details.getByRole("term")).toContainText(["Firmware"])
      await expect(details.getByRole("definition")).toContainText([
        "2.5.1Update available: 3.1.4",
      ])
    })

    await test.step("Show no firmware for other controller types", async () => {
      await page.getByRole("link", { name: "Throttle" }).click()
      await expect(
        page.getByRole("heading", { name: "Throttle" }),
      ).toBeVisible()
      await expect(details.getByRole("term")).not.toContainText(["Firmware"])
    })
  })

  test("Controller Management - Details update the firmware and open the drawer to install it", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const details = controllerManagementPage.getDetailsSection()
    const lastUpdatedSerial = async () => {
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      return command?.key === "CommandControllerAction" &&
        command.payload.action === "updateFirmware"
        ? command.payload.serial
        : undefined
    }

    await test.step("Update the firmware of a MobiFlight controller", async () => {
      await controllerManagementPage.initWithOutputControllers()
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await details.getByRole("button", { name: "Update firmware" }).click()
      await expect.poll(lastUpdatedSerial).toBe("SN-OVERHEAD")
    })

    await test.step("Install the firmware on a compatible board", async () => {
      await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await details.getByRole("link", { name: "Install firmware" }).click()
      await expect(controllerManagementPage.getInstallDrawer()).toBeVisible()
      await expect(page).toHaveURL(/\/controllers\/PORT-COM3\/install$/)
      await controllerManagementPage
        .getInstallDrawer()
        .getByRole("button", { name: "Cancel" })
        .click()
      await expect(controllerManagementPage.getInstallDrawer()).toHaveCount(0)
    })

    await test.step("Offer no install for disabled or busy ports", async () => {
      for (const name of ["Arduino Pro Micro", "Arduino Nano"]) {
        await page.getByRole("link", { name }).click()
        await expect(page.getByRole("heading", { name })).toBeVisible()
        await expect(
          details.getByRole("link", { name: "Install firmware" }),
        ).toHaveCount(0)
      }
    })
  })

  test("Controller Management - Details explain how to free a port that is in use", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
    const details = controllerManagementPage.getDetailsSection()
    const hint = "Another application is using"

    await test.step("Explain the fix for a port in use", async () => {
      await page.getByRole("link", { name: "Arduino Nano" }).click()
      await expect(details.getByRole("definition")).toContainText([
        "Another application is using the port. Close that application, then reconnect the controller.",
      ])
    })

    await test.step("Show no hint for a controller that is not responding", async () => {
      await page.getByRole("link", { name: "Arduino Uno" }).click()
      await expect(
        page.getByRole("heading", { name: "Arduino Uno" }),
      ).toBeVisible()
      await expect(details).not.toContainText(hint)
    })
  })

  test("Controller Management - List offers to update or install the firmware", async ({
    controllerManagementPage,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const item = (name: string) =>
      controllerManagementPage.getControllerItems().filter({ hasText: name })
    const lastUpdatedSerial = async () => {
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      return command?.key === "CommandControllerAction" &&
        command.payload.action === "updateFirmware"
        ? command.payload.serial
        : undefined
    }

    await test.step("Update the firmware of a MobiFlight controller", async () => {
      await controllerManagementPage.initWithOutputControllers()
      const button = item("Overhead Panel").getByRole("button", {
        name: "Update firmware",
      })
      await button.click()
      await expect.poll(lastUpdatedSerial).toBe("SN-OVERHEAD")
      await expect(
        item("Throttle").getByRole("button", { name: "Update firmware" }),
      ).toHaveCount(0)
    })

    await test.step("Install the firmware on a compatible board", async () => {
      await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
      await item("Arduino Mega 2560")
        .getByRole("link", { name: "Install firmware" })
        .click()
      await expect(controllerManagementPage.getInstallDrawer()).toBeVisible()
      await expect(
        controllerManagementPage.getInstallDrawer().getByRole("heading", {
          name: "Install firmware",
        }),
      ).toBeVisible()
      await controllerManagementPage
        .getInstallDrawer()
        .getByRole("button", { name: "Cancel" })
        .click()
    })

    await test.step("Offer no install for disabled or busy ports", async () => {
      for (const name of ["Arduino Pro Micro", "Arduino Nano"]) {
        await expect(item(name)).toBeVisible()
        await expect(
          item(name).getByRole("link", { name: "Install firmware" }),
        ).toHaveCount(0)
      }
    })

    await test.step("Offer no install for a board without firmware MobiFlight can install", async () => {
      await mobiFlightPage.publishMessage({
        key: "ConnectedControllers",
        payload: {
          Controllers: [
            {
              Name: "Rowsfire GD32",
              Serial: "PORT-COM13",
              Port: "COM13",
              ConnectionStatus: "Detected",
              Enabled: true,
              Devices: [],
              FirmwareOptions: [],
            },
          ],
        },
      })
      await expect(item("Rowsfire GD32")).toBeVisible()
      await expect(
        item("Rowsfire GD32").getByRole("link", { name: "Install firmware" }),
      ).toHaveCount(0)
      await mobiFlightPage.page
        .getByRole("link", { name: "Rowsfire GD32" })
        .click()
      await expect(controllerManagementPage.getDetailsSection()).toContainText(
        "Compatible controller",
      )
      await expect(
        controllerManagementPage
          .getDetailsSection()
          .getByRole("link", { name: "Install firmware" }),
      ).toHaveCount(0)
    })
  })

  test("Controller Management - Install drawer preselects the only firmware that fits, and Install starts the job", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const drawer = controllerManagementPage.getInstallDrawer()
    const installButton = drawer.getByRole("button", {
      name: "Install",
      exact: true,
    })

    await test.step("Preselect the only firmware that fits", async () => {
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await controllerManagementPage
        .getDetailsSection()
        .getByRole("link", { name: "Install firmware" })
        .click()
      await expect(drawer).toContainText("Board at COM3 · Arduino Mega 2560")
      await expect(
        drawer.getByRole("radio", { name: /Arduino Mega 2560/ }),
      ).toBeChecked()
      // only MobiFlight firmware fits, so there's nothing to switch between
      await expect(drawer.getByRole("tablist")).toHaveCount(0)
      await expect(drawer.getByRole("button", { name: "Change" })).toHaveCount(
        0,
      )
    })

    await test.step("Install the firmware and show the job in the details", async () => {
      await installButton.click()
      await expect
        .poll(async () => (await mobiFlightPage.getTrackedCommands())?.pop())
        .toMatchObject({
          key: "CommandControllerAction",
          payload: {
            action: "installFirmware",
            serial: "PORT-COM3",
            mobiFlightType: "MobiFlight Mega",
          },
        })
      await expect(drawer).toHaveCount(0)
      await expect(page).toHaveURL(/\/controllers\/PORT-COM3$/)
    })

    await test.step("Ask for the firmware when several fit", async () => {
      await controllerManagementPage.initWithCompatibleBoard([
        // a CH340 clone matches the Mega, Nano and Uno definitions
        {
          MobiFlightType: "MobiFlight Mega",
          FriendlyName: "Arduino Mega 2560",
          Version: "3.1.4",
          PartnerLevel: "Core",
        },
        {
          MobiFlightType: "MobiFlight Nano",
          FriendlyName: "Arduino Nano",
          Version: "3.1.4",
          PartnerLevel: "Core",
        },
      ])
      await controllerManagementPage
        .getDetailsSection()
        .getByRole("link", { name: "Install firmware" })
        .click()
      await expect(drawer.getByRole("radio", { checked: true })).toHaveCount(0)
      await expect(installButton).toBeDisabled()
      await drawer.getByRole("radio", { name: /MobiFlight Nano/ }).click()
      await expect(installButton).toBeEnabled()
      await expect(
        drawer.getByRole("radio", { name: /MobiFlight Nano/ }),
      ).toBeChecked()
    })
  })

  test("Controller Management - Install drawer offers partner and community firmware in their own tabs", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const drawer = controllerManagementPage.getInstallDrawer()
    await controllerManagementPage.initWithCompatibleBoard([
      {
        MobiFlightType: "MobiFlight Mega",
        FriendlyName: "Arduino Mega 2560",
        Version: "3.1.4",
        PartnerLevel: "Core",
        ImageUrl: "/Boards/mobiflight_mega.png",
      },
      {
        MobiFlightType: "CoreFlightTech FCU",
        FriendlyName: "CoreFlightTech FCU",
        Version: "9.0.0",
        PartnerLevel: "Partner",
        Community: { Project: "CoreFlightTech" },
      },
      {
        MobiFlightType: "Kav Mega",
        FriendlyName: "Kav Mega",
        Version: "2.6.1",
        PartnerLevel: "Partner",
        Community: { Project: "KAV Simulations" },
      },
      {
        MobiFlightType: "MobiFlight GenericI2C Mega",
        FriendlyName: "Mobiflight GenericI2C Mega",
        Version: "2.5.0",
        PartnerLevel: "Community",
        Community: { Project: "Mobiflight GenericI2C" },
      },
    ])
    await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
    await controllerManagementPage
      .getDetailsSection()
      .getByRole("link", { name: "Install firmware" })
      .click()

    await test.step("Start on the MobiFlight tab, with nothing selected", async () => {
      await expect(drawer.getByRole("tab")).toHaveText([
        "MobiFlight firmware1",
        "Partner products2",
        "Community products1",
      ])
      await expect(
        drawer.getByRole("tab", { name: /MobiFlight firmware/ }),
      ).toHaveAttribute("aria-selected", "true")
      await expect(drawer.getByRole("radio", { checked: true })).toHaveCount(0)
      await expect(
        drawer.getByRole("button", { name: "Install", exact: true }),
      ).toBeDisabled()
      await expect(
        drawer.getByRole("img", { name: "Arduino Mega 2560" }),
      ).toHaveAttribute("src", "/Boards/mobiflight_mega.png")
    })

    await test.step("Group the partner products by brand", async () => {
      await drawer.getByRole("tab", { name: /Partner products/ }).click()
      await expect(drawer.getByRole("heading", { level: 4 })).toHaveText([
        "CoreFlightTech",
        "KAV Simulations",
      ])
      await drawer.getByRole("radio", { name: /CoreFlightTech FCU/ }).click()
      await expect(
        drawer.getByRole("radio", { name: /CoreFlightTech FCU/ }),
      ).toBeChecked()
    })

    await test.step("Show only the selected firmware after the pick", async () => {
      for (const tab of await drawer.getByRole("tab").all()) {
        await expect(tab).toBeDisabled()
      }
      await expect(drawer.getByRole("heading", { level: 4 })).toHaveText([
        "CoreFlightTech",
      ])
      await expect(
        drawer.getByRole("region", { name: "Firmware" }).getByRole("radio"),
      ).toHaveCount(1)
      await expect(
        drawer.getByRole("radio", { name: /CoreFlightTech FCU/ }),
      ).toBeChecked()
    })

    await test.step("Change opens the list on the tab of the selected firmware", async () => {
      await drawer.getByRole("button", { name: "Change" }).click()
      await expect(
        drawer.getByRole("tab", { name: /Partner products/ }),
      ).toHaveAttribute("aria-selected", "true")
      await expect(
        drawer.getByRole("radio", { name: /CoreFlightTech FCU/ }),
      ).toBeChecked()
    })

    await test.step("List the community products", async () => {
      await drawer.getByRole("tab", { name: /Community products/ }).click()
      await expect(drawer).toContainText(
        "Controllers built and shared by the community.",
      )
      // boards without a picture show the MobiFlight logo instead
      await expect(
        drawer.getByRole("img", { name: "Mobiflight GenericI2C Mega" }),
      ).toBeVisible()
      await drawer
        .getByRole("radio", { name: /MobiFlight GenericI2C Mega/ })
        .click()
    })

    await test.step("Install the selected firmware", async () => {
      await drawer.getByRole("button", { name: "Install", exact: true }).click()
      await expect
        .poll(async () => (await mobiFlightPage.getTrackedCommands())?.pop())
        .toMatchObject({
          key: "CommandControllerAction",
          payload: {
            action: "installFirmware",
            serial: "PORT-COM3",
            mobiFlightType: "MobiFlight GenericI2C Mega",
          },
        })
    })
  })

  test("Controller Management - Install drawer offers the predefined device configurations of the firmware", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const drawer = controllerManagementPage.getInstallDrawer()
    const deviceConfigurationSection = drawer.getByRole("region", {
      name: "Device configuration",
    })
    await controllerManagementPage.initWithCompatibleBoard([
      {
        MobiFlightType: "MobiFlight Mega",
        FriendlyName: "Arduino Mega 2560",
        Version: "3.1.4",
        PartnerLevel: "Core",
        DeviceConfigs: [
          {
            Name: "Prototyping Board",
            Description:
              "The device definitions for the Prototyping Board from the Community Shop",
            File: "prototyping-board.mega.mfmc",
            Featured: true,
          },
          {
            Name: "Prototyping Board - Multiplexer (SMD)",
            Description:
              "The device definitions, with SMD Multiplexer, for the Prototyping Board from the Community Shop",
            File: "prototyping-board.mega.multiplexer.smd.mfmc",
            Featured: true,
          },
          {
            Name: "Prototyping Board - v2.1",
            Description:
              "The device definitions for the Prototyping Board with version 2.1.x, now legacy",
            File: "prototyping-board.v2.1.mega.mfmc",
            Featured: false,
          },
        ],
      },
      {
        MobiFlightType: "MobiFlight Nano",
        FriendlyName: "Arduino Nano",
        Version: "3.1.4",
        PartnerLevel: "Core",
      },
    ])
    await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
    await controllerManagementPage
      .getDetailsSection()
      .getByRole("link", { name: "Install firmware" })
      .click()

    await test.step("Ask nothing about the device configuration before a firmware is selected", async () => {
      await expect(drawer.getByRole("radio", { checked: true })).toHaveCount(0)
      await expect(deviceConfigurationSection).toHaveCount(0)
    })

    await test.step("Offer only Build your own when the firmware ships none", async () => {
      await drawer.getByRole("radio", { name: /MobiFlight Nano/ }).click()
      await expect(deviceConfigurationSection.getByRole("radio")).toHaveCount(1)
      await expect(
        deviceConfigurationSection.getByRole("radio", {
          name: /Build your own/,
        }),
      ).toBeChecked()
      await expect(
        deviceConfigurationSection.getByRole("heading", {
          name: "Predefined configurations",
        }),
      ).toHaveCount(0)
    })

    await test.step("List the featured configurations after Build your own", async () => {
      await drawer.getByRole("button", { name: "Change" }).click()
      await drawer.getByRole("radio", { name: /MobiFlight Mega/ }).click()
      await expect(
        deviceConfigurationSection.getByRole("radio", {
          name: /Build your own/,
        }),
      ).toBeChecked()
      await expect(
        deviceConfigurationSection.getByRole("heading", {
          name: "Predefined configurations",
        }),
      ).toBeVisible()
      await expect(
        deviceConfigurationSection.getByRole("radio", { name: /Prototyping/ }),
      ).toHaveCount(2)
      await expect(deviceConfigurationSection).toContainText(
        "The device definitions for the Prototyping Board from the Community Shop",
      )
    })

    await test.step("Show the other configurations under More configurations", async () => {
      await deviceConfigurationSection
        .getByRole("button", { name: "More configurations (1)" })
        .click()
      await expect(
        deviceConfigurationSection.getByRole("radio", { name: /Prototyping/ }),
      ).toHaveCount(3)
    })

    await test.step("Install the firmware with the selected configuration", async () => {
      await drawer.getByText("Prototyping Board", { exact: true }).click()
      await expect(
        deviceConfigurationSection.getByRole("radio", {
          name: /^Prototyping Board The device definitions for the Prototyping Board from/,
        }),
      ).toBeChecked()
      await drawer.getByRole("button", { name: "Install", exact: true }).click()
      await expect
        .poll(async () => (await mobiFlightPage.getTrackedCommands())?.pop())
        .toMatchObject({
          key: "CommandControllerAction",
          payload: {
            action: "installFirmware",
            serial: "PORT-COM3",
            mobiFlightType: "MobiFlight Mega",
            deviceConfig: "prototyping-board.mega.mfmc",
          },
        })
    })
  })

  test("Controller Management - Install drawer offers only the bundled device configurations of a finished partner product", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const drawer = controllerManagementPage.getInstallDrawer()
    const deviceConfigurationSection = drawer.getByRole("region", {
      name: "Device configuration",
    })
    await controllerManagementPage.initWithCompatibleBoard([
      {
        MobiFlightType: "CoreFlightTech EFIS",
        FriendlyName: "CoreFlightTech EFIS",
        Version: "1.0.0",
        PartnerLevel: "Partner",
        DeviceConfigs: [
          {
            Name: "EFIS Captain",
            Description: "The device definitions for the captain side",
            File: "coreflighttech.efis.cpt.mfmc",
            Featured: true,
          },
          {
            Name: "EFIS First Officer",
            Description: "The device definitions for the first officer side",
            File: "coreflighttech.efis.fo.mfmc",
            Featured: true,
          },
        ],
        UsesBundledDeviceConfig: true,
      },
    ])
    await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
    await controllerManagementPage
      .getDetailsSection()
      .getByRole("link", { name: "Install firmware" })
      .click()

    await test.step("Preselect the first bundled configuration instead of Build your own", async () => {
      await expect(
        deviceConfigurationSection.getByRole("radio", {
          name: /Build your own/,
        }),
      ).toHaveCount(0)
      await expect(
        deviceConfigurationSection.getByRole("radio", { name: /EFIS Captain/ }),
      ).toBeChecked()
    })

    await test.step("Install the firmware with the selected configuration", async () => {
      await drawer.getByRole("button", { name: "Install", exact: true }).click()
      await expect
        .poll(async () => (await mobiFlightPage.getTrackedCommands())?.pop())
        .toMatchObject({
          key: "CommandControllerAction",
          payload: {
            action: "installFirmware",
            serial: "PORT-COM3",
            mobiFlightType: "CoreFlightTech EFIS",
            deviceConfig: "coreflighttech.efis.cpt.mfmc",
          },
        })
    })
  })

  test("Controller Management - Install shows the job and offers to try again", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    const details = controllerManagementPage.getDetailsSection()
    const job: FirmwareJob = {
      Serial: "PORT-COM3",
      Name: "Arduino Mega 2560",
      Step: "InstallFirmware",
      StepNumber: 1,
      StepCount: 1,
      Failed: false,
    } as const

    await test.step("Show the running job", async () => {
      await controllerManagementPage.initWithCompatibleBoard(undefined, job)
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await expect(
        details.getByRole("progressbar", { name: "Arduino Mega 2560" }),
      ).toHaveAttribute("aria-valuetext", /installing the firmware/)
      await expect(
        details.getByRole("link", { name: "Install firmware" }),
      ).toHaveCount(0)
    })

    await test.step("Open the drawer again after a failed job", async () => {
      await controllerManagementPage.initWithCompatibleBoard(undefined, {
        ...job,
        Failed: true,
      })
      await expect(details).toContainText("Installing the firmware failed.")
      await details.getByRole("link", { name: "Try again" }).click()
      await expect(controllerManagementPage.getInstallDrawer()).toBeVisible()
    })
  })

  test("Controller Management - Install a board in bootloader mode and wait for it to connect", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    const details = controllerManagementPage.getDetailsSection()

    await test.step("Offer the install for a board in bootloader mode", async () => {
      await controllerManagementPage.initWithBoardInBootloaderMode()
      await page.getByRole("link", { name: "Raspberry Pico" }).click()
      await expect(
        details.getByRole("link", { name: "Install firmware" }),
      ).toBeVisible()
    })

    await test.step("Show the Raspberry Pi logo for a Pico in bootloader mode", async () => {
      const pico = controllerManagementPage
        .getControllerItems()
        .filter({ hasText: "Raspberry Pico" })
      await expect(
        pico.getByTestId("controller-icon").getByRole("img"),
      ).toHaveAttribute("src", "/controller/board/raspberry-pi.png")
    })

    await test.step("Explain why a board in bootloader mode can't be disabled", async () => {
      const enabledSwitch = details.getByRole("switch", {
        name: "Enable Raspberry Pico",
      })
      await expect(enabledSwitch).toBeDisabled()
      await expect(
        details
          .getByTitle("We can’t disable a controller in boot mode.")
          .getByRole("switch"),
      ).toBeVisible()
    })

    await test.step("Show that the job waits for the board to connect", async () => {
      await controllerManagementPage.initWithBoardInBootloaderMode({
        Serial: "PORT-E:\\",
        Name: "Raspberry Pico",
        Step: "WaitForControllerConnect",
        StepNumber: 2,
        StepCount: 3,
        Failed: false,
      })
      await expect(
        details.getByRole("progressbar", { name: "Raspberry Pico" }),
      ).toHaveAttribute(
        "aria-valuetext",
        /Step 2 of 3 · waiting for the controller to connect/,
      )
    })
  })

  test("Controller Management - Install reconnects to a board that keeps its port", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    const details = controllerManagementPage.getDetailsSection()
    const reconnectJob = {
      Serial: "PORT-COM3",
      Name: "Arduino Mega 2560",
      Step: "ReconnectController" as const,
      StepNumber: 2,
      StepCount: 3,
      Failed: false,
    }

    await test.step("Show that the job connects to the controller again", async () => {
      await controllerManagementPage.initWithCompatibleBoard(
        undefined,
        reconnectJob,
      )
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await expect(
        details.getByRole("progressbar", { name: "Arduino Mega 2560" }),
      ).toHaveAttribute(
        "aria-valuetext",
        /Step 2 of 3 · connecting to the controller/,
      )
    })

    await test.step("Offer to try again when the controller didn't respond", async () => {
      await controllerManagementPage.initWithCompatibleBoard(undefined, {
        ...reconnectJob,
        Failed: true,
      })
      await expect(details).toContainText(
        "The controller didn’t respond after flashing.",
      )
      await expect(
        details.getByRole("link", { name: "Try again" }),
      ).toBeVisible()
    })
  })

  test("Controller Management - A controller keeps its place in the list while its firmware job renames it", async ({
    controllerManagementPage,
  }) => {
    await controllerManagementPage.gotoPage()
    const items = controllerManagementPage.getControllerItems()

    await test.step("Sort by the name the controller had when the job started", async () => {
      await controllerManagementPage.initWithControllerInstalledFromCOM3({
        Serial: "PORT-COM3",
        Name: "Arduino Mega 2560",
        Step: "UploadDeviceConfiguration",
        StepNumber: 3,
        StepCount: 3,
        Failed: false,
      })
      await expect(items).toHaveText([/MobiFlight Mega/, /Glareshield/])
    })

    await test.step("Sort by the new name once the job is done", async () => {
      await controllerManagementPage.initWithControllerInstalledFromCOM3()
      await expect(items).toHaveText([/Glareshield/, /MobiFlight Mega/])
    })
  })

  test("Controller Management - Install keeps showing the controller while its new serial uploads the device configuration", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    const details = controllerManagementPage.getDetailsSection()
    await controllerManagementPage.initWithCompatibleBoard()
    await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
    await expect(
      page.getByRole("heading", { name: "Arduino Mega 2560" }),
    ).toBeVisible()

    await test.step("Show the upload on the new controller", async () => {
      await controllerManagementPage.uploadDeviceConfigurationAfterInstall()
      await expect(page).toHaveURL(/\/controllers\/PORT-COM3$/)
      await expect(
        controllerManagementPage
          .getControllerItems()
          .filter({ hasText: "MobiFlight Mega" }),
      ).toHaveAttribute("aria-current", "true")
      await expect(
        details.getByRole("progressbar", { name: "MobiFlight Mega" }),
      ).toHaveAttribute("aria-valuetext", /uploading the device configuration/)
    })

    await test.step("Offer to try again when the upload failed", async () => {
      await controllerManagementPage.uploadDeviceConfigurationAfterInstall(true)
      await expect(details).toContainText(
        "Uploading the device configuration failed.",
      )
      await expect(
        details.getByRole("button", { name: "Try again" }),
      ).toBeVisible()
    })

    await test.step("Show the result once the job finished", async () => {
      await controllerManagementPage.finishFirmwareInstall(
        "UploadDeviceConfiguration",
      )
      await expect(page).toHaveURL(/\/controllers\/SN-NEW$/)
      await expect(details).toContainText(
        "Successfully applied device configuration",
      )
    })
  })

  test("Controller Management - Install leads to the device configuration of the new controller", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()

    await test.step("Stay where the user went in the meantime", async () => {
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await expect(
        page.getByRole("heading", { name: "Radio Panel" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareInstall()
      await expect(page).toHaveURL(/\/controllers\/SN-RADIO$/)
    })

    await test.step("Open the device configuration while the user is still on the board", async () => {
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await expect(
        page.getByRole("heading", { name: "Arduino Mega 2560" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareInstall()
      await expect(page).toHaveURL(/\/controllers\/SN-NEW\/edit$/)
      await expect(
        page.getByRole("heading", { name: "Edit device configuration" }),
      ).toBeVisible()
      await expect(page.getByText("MobiFlight Mega")).toBeVisible()
    })

    const success = page.getByText("Successfully installed firmware")

    await test.step("Show for a moment that the install succeeded", async () => {
      await expect(success).toBeVisible()
      await expect(success).toHaveCount(0)
    })

    await test.step("Show the success only once when leaving early and going back, or reloading", async () => {
      await controllerManagementPage.gotoPage()
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await expect(
        page.getByRole("heading", { name: "Arduino Mega 2560" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareInstall()
      await expect(success).toBeVisible()
      await page.getByRole("button", { name: "Go back" }).click()
      await expect(
        page.getByRole("heading", { name: "MobiFlight Mega" }),
      ).toBeVisible()
      await page.goBack()
      await expect(
        page.getByRole("heading", { name: "Edit device configuration" }),
      ).toBeVisible()
      // no retry: the success would disappear by itself
      expect(await success.count()).toBe(0)

      await page.reload({ waitUntil: "networkidle" })
      await controllerManagementPage.mobiFlightPage.publishMessage({
        key: "ConnectedControllers",
        payload: {
          Controllers: [
            {
              Name: "MobiFlight Mega",
              Serial: "SN-NEW",
              ConnectionStatus: "Detected",
              Enabled: true,
              Devices: [],
            },
          ],
        },
      })
      await expect(page.getByText("MobiFlight Mega")).toBeVisible()
      expect(await success.count()).toBe(0)
    })

    await test.step("Show the details when the install uploaded a device configuration", async () => {
      await controllerManagementPage.gotoPage()
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Arduino Mega 2560" }).click()
      await expect(
        page.getByRole("heading", { name: "Arduino Mega 2560" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareInstall(
        "UploadDeviceConfiguration",
      )
      await expect(page).toHaveURL(/\/controllers\/SN-NEW$/)
      await expect(controllerManagementPage.getDetailsSection()).toContainText(
        "Successfully applied device configuration",
      )
    })
  })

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
      await expect(page).toHaveURL(/\/controllers\/SN-OVERHEAD\/edit$/)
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
      await expect(page).toHaveURL(/\/controllers\/SN-RADIO\/edit$/)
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
    })

    await test.step("Show all pins, with the used ones disabled", async () => {
      await pin.click()
      const options = page.getByRole("option")
      await expect(options).toHaveText(["2", "3", "8", "20", "21", "22", "23"])
      // its own pin stays enabled; the LCD display uses 20 and 21
      const enabledOptions = page.getByRole("option", { disabled: false })
      await expect(enabledOptions).toHaveText(["8", "23"])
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
      await name.fill("Battery 1")
      await expect(rows.first()).toHaveText(/^Battery 1.*22$/)
      await expect(applyButton).toBeVisible()
    })

    await test.step("Change the name back", async () => {
      await name.fill("Battery master")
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

    await test.step("Offer nothing to apply when a change is undone by hand", async () => {
      await devices.getByRole("button", { name: "Battery master" }).click()
      await name.fill("Battery 1")
      await expect(applyButton).toBeVisible()
      await name.fill("Battery master")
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

    await test.step("Show no problem before the user applies the changes", async () => {
      await name.fill("Battery: 1")
      await expect(name).toHaveAttribute("aria-invalid", "false")
    })

    await test.step("Show the problem of another device", async () => {
      await devices.getByRole("button", { name: "Heading knob" }).click()
      await applyButton.click()
      await expect(name).toHaveValue("Battery: 1")
      await expect(name).toHaveAttribute("aria-invalid", "true")
      await expect(name).toHaveAccessibleDescription(
        "These characters are not allowed: : . ; , # / |",
      )
    })

    await test.step("Update the problem while the user types", async () => {
      await name.fill("")
      await expect(name).toHaveAccessibleDescription("Please enter a name.")
      await name.fill("1234567890123456789012345")
      await expect(name).toHaveAccessibleDescription(
        "The name can have up to 24 characters.",
      )
      await name.fill("123456789012345678901234")
      await expect(name).toHaveAttribute("aria-invalid", "false")
    })

    for (const character of [":", ".", ";", ",", "#", "/", "|"]) {
      await test.step(`Don't allow ${character} in a name`, async () => {
        await name.fill(`A${character}B`)
        await expect(name).toHaveAttribute("aria-invalid", "true")
      })
    }

    await test.step("Stay on the device that got a used name", async () => {
      await name.fill("Battery master")
      await devices.getByRole("button", { name: "Heading knob" }).click()
      await name.fill("Battery master")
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
      await name.fill("")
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
    const uploadJob = {
      Serial: "SN-OVERHEAD",
      Name: "Overhead Panel",
      Step: "UploadDeviceConfiguration",
      StepNumber: 1,
      StepCount: 1,
    } as const

    await test.step("Don't upload while a name has a problem", async () => {
      await name.fill("Battery: 1")
      await applyButton.click()
      await expect(name).toHaveAttribute("aria-invalid", "true")
      expect(await mobiFlightPage.getTrackedCommands()).toHaveLength(0)
    })

    await test.step("Upload all devices", async () => {
      await name.fill("Battery 1")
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
      await name.fill("Battery 2")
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
      // on the button and on the form
      await expect(
        page.getByTitle("Update the firmware to make changes."),
      ).toHaveCount(2)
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
      ).toHaveCount(2)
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

  test("Controller Management - Details remove the firmware after confirming", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const details = controllerManagementPage.getDetailsSection()
    const dialog = page.getByRole("dialog")
    const lastCommand = async () =>
      (await mobiFlightPage.getTrackedCommands())?.pop()
    const removeCommand = {
      key: "CommandControllerAction",
      payload: { action: "removeFirmware", serial: "SN-OVERHEAD" },
    }

    await test.step("Offer it only where the board definition allows it", async () => {
      await controllerManagementPage.initWithOutdatedControllers()
      for (const name of ["Annunciator Panel", "Throttle"]) {
        await page.getByRole("link", { name }).click()
        await expect(page.getByRole("heading", { name })).toBeVisible()
        await expect(
          details.getByRole("button", { name: "Remove firmware" }),
        ).toHaveCount(0)
      }
    })

    await test.step("Keep the firmware", async () => {
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await details.getByRole("button", { name: "Remove firmware" }).click()
      await expect(
        dialog.getByRole("heading", {
          name: "Remove the firmware from Overhead Panel?",
        }),
      ).toBeVisible()
      await dialog.getByRole("button", { name: "Keep firmware" }).click()
      await expect(dialog).toHaveCount(0)
      expect(await lastCommand()).toBeUndefined()
    })

    await test.step("Remove the firmware", async () => {
      await details.getByRole("button", { name: "Remove firmware" }).click()
      await dialog.getByRole("button", { name: "Remove firmware" }).click()
      await expect(dialog).toHaveCount(0)
      await expect.poll(lastCommand).toMatchObject(removeCommand)
    })

    await test.step("Show the job and try again after a failure", async () => {
      const job: FirmwareJob = {
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "RemoveFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      } as const
      await controllerManagementPage.initWithOutdatedControllers({
        "SN-OVERHEAD": job,
      })
      await expect(
        details.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toHaveAttribute("aria-valuetext", /removing the firmware/)
      await expect(
        details.getByRole("button", { name: "Remove firmware" }),
      ).toHaveCount(0)

      await controllerManagementPage.initWithOutdatedControllers({
        "SN-OVERHEAD": { ...job, Failed: true },
      })
      await expect(details).toContainText("Removing the firmware failed.")
      await details.getByRole("button", { name: "Try again" }).click()
      await expect.poll(lastCommand).toMatchObject({
        key: "CommandControllerAction",
        payload: { action: "retryFirmwareJob", serial: "SN-OVERHEAD" },
      })
    })

    await test.step("Show that the job finishes the removal", async () => {
      await controllerManagementPage.initWithOutdatedControllers({
        "SN-OVERHEAD": {
          Serial: "SN-OVERHEAD",
          Name: "Overhead Panel",
          Step: "ClearFirmwareInfo",
          StepNumber: 2,
          StepCount: 2,
          Failed: false,
        },
      })
      await expect(
        details.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toHaveAttribute("aria-valuetext", /Step 2 of 2 · finishing the removal/)
    })
  })

  test("Controller Management - Removing the firmware leads to the port the controller became", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()

    await test.step("Stay where the user went in the meantime", async () => {
      await controllerManagementPage.initWithOutdatedControllers()
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await expect(
        page.getByRole("heading", { name: "Radio Panel" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareRemoval()
      await expect(page).toHaveURL(/\/controllers\/SN-RADIO$/)
    })

    await test.step("Show the port while the user is still on the controller", async () => {
      await controllerManagementPage.initWithOutdatedControllers()
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await expect(
        page.getByRole("heading", { name: "Overhead Panel" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareRemoval()
      await expect(page).toHaveURL(/\/controllers\/PORT-COM5$/)
      await expect(
        page.getByRole("heading", { name: "Arduino Mega 2560" }),
      ).toBeVisible()
      await expect(
        controllerManagementPage.getControllerItems().filter({
          hasText: "Overhead Panel",
        }),
      ).toHaveCount(0)
    })
  })

  test("Controller Management - Show for a moment that a firmware job succeeded", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    const details = controllerManagementPage.getDetailsSection()
    const item = (name: string) =>
      controllerManagementPage.getControllerItems().filter({ hasText: name })

    await test.step("Show the removed firmware, then offer to install it", async () => {
      await controllerManagementPage.initWithOutdatedControllers()
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await expect(
        page.getByRole("heading", { name: "Overhead Panel" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareRemoval()
      await expect(details).toContainText("Successfully removed firmware")
      await expect(item("Arduino Mega 2560")).toContainText(
        "Successfully removed firmware",
      )
      // like the progress, the success takes the place of the actions
      await expect(item("Arduino Mega 2560").getByRole("switch")).toHaveCount(0)
      await expect(
        details.getByRole("link", { name: "Install firmware" }),
      ).toHaveCount(0)

      // after a moment the controller shows its normal state again
      await expect(
        details.getByRole("link", { name: "Install firmware" }),
      ).toBeVisible()
      await expect(details).not.toContainText("Successfully removed firmware")
      await expect(item("Arduino Mega 2560")).not.toContainText(
        "Successfully removed firmware",
      )
      await expect(item("Arduino Mega 2560").getByRole("switch")).toBeVisible()
    })

    await test.step("Show the installed firmware in the list", async () => {
      await controllerManagementPage.initWithCompatibleBoard()
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await expect(
        page.getByRole("heading", { name: "Radio Panel" }),
      ).toBeVisible()
      await controllerManagementPage.finishFirmwareInstall()
      await expect(item("MobiFlight Mega")).toContainText(
        "Successfully installed firmware",
      )
    })

    await test.step("Show the updated firmware and stay on the controller", async () => {
      await controllerManagementPage.initWithOutdatedControllers()
      await page.getByRole("link", { name: "Glareshield" }).click()
      await expect(
        page.getByRole("heading", { name: "Glareshield" }),
      ).toBeVisible()
      await controllerManagementPage.mobiFlightPage.publishMessage({
        key: "FirmwareJobFinished",
        payload: {
          Serial: "SN-GLARE",
          ControllerSerial: "SN-GLARE",
          Step: "UpdateFirmware",
        },
      })
      await expect(details).toContainText("Successfully updated firmware")
      await expect(item("Glareshield")).toContainText(
        "Successfully updated firmware",
      )
      await expect(page).toHaveURL(/\/controllers\/SN-GLARE$/)
    })
  })

  test("Controller Management - List shows the version change only for outdated controllers", async ({
    controllerManagementPage,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithOutdatedControllers()
    const item = (name: string) =>
      controllerManagementPage.getControllerItems().filter({ hasText: name })

    await expect(item("Overhead Panel")).toContainText("2.5.1")
    await expect(item("Overhead Panel")).toContainText("3.1.4")
    await expect(item("Annunciator Panel")).not.toContainText("3.1.4")
  })

  test("Controller Management - Update all starts a firmware update for every outdated controller", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const running = (serial: string, name: string): FirmwareJob => ({
      Serial: serial,
      Name: name,
      Step: "UpdateFirmware",
      StepNumber: 1,
      StepCount: 1,
      Failed: false,
    })

    await test.step("Update the outdated controllers, retry failed ones, skip running ones", async () => {
      await controllerManagementPage.initWithOutdatedControllers({
        "SN-RADIO": { ...running("SN-RADIO", "Radio Panel"), Failed: true },
        "SN-GLARE": running("SN-GLARE", "Glareshield"),
      })
      await page.getByRole("button", { name: "Update all (2)" }).click()
      const commands = await mobiFlightPage.getTrackedCommands()
      const updatedSerials = commands
        ?.filter(
          (command) =>
            command.key === "CommandControllerAction" &&
            command.payload.action === "updateFirmware",
        )
        .map((command) => command.payload.serial)
      expect(updatedSerials).toEqual(["SN-OVERHEAD", "SN-RADIO"])
    })

    await test.step("Show that the updates run when nothing is left to start", async () => {
      await controllerManagementPage.initWithOutdatedControllers({
        "SN-OVERHEAD": running("SN-OVERHEAD", "Overhead Panel"),
        "SN-RADIO": running("SN-RADIO", "Radio Panel"),
        "SN-GLARE": running("SN-GLARE", "Glareshield"),
      })
      await expect(
        page.getByRole("button", { name: "Updating…" }),
      ).toBeDisabled()
    })

    await test.step("Offer no update all when every firmware is up to date", async () => {
      await controllerManagementPage.initWithOutputShiftRegisterController()
      await expect(
        page.getByRole("listitem").filter({ hasText: "Annunciator Panel" }),
      ).toBeVisible()
      await expect(
        page.getByRole("button", { name: /Update all|Updating/ }),
      ).toHaveCount(0)
    })
  })

  test("Controller Management - List shows the progress and failure of a firmware job", async ({
    controllerManagementPage,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const item = controllerManagementPage
      .getControllerItems()
      .filter({ hasText: "Overhead Panel" })

    await test.step("Show only name, type and progress while the job runs", async () => {
      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      })
      await expect(item).toHaveAttribute("aria-busy", "true")
      const progressBar = item.getByRole("progressbar", {
        name: "Overhead Panel",
      })
      await expect(progressBar).toHaveAttribute(
        "aria-valuetext",
        "Step 1 of 1 · updating the firmware",
      )
      // the current step counts as half done
      await expect(progressBar).toHaveAttribute("aria-valuenow", "50")
      await expect(item).toContainText("Step 1 of 1 · updating the firmware")
      await expect(item).toContainText("MobiFlight")
      await expect(item).not.toContainText("Detected")
      await expect(item.getByRole("button")).toHaveCount(0)
      await expect(item.getByRole("switch")).toHaveCount(0)

      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 2,
        StepCount: 2,
        Failed: false,
      })
      await expect(progressBar).toHaveAttribute("aria-valuenow", "75")
    })

    await test.step("Name the failed step and try again", async () => {
      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: true,
      })
      await expect(item).not.toHaveAttribute("aria-busy")
      await expect(item).toContainText("Updating the firmware failed.")
      await expect(item.getByRole("progressbar")).toHaveCount(0)
      await expect(
        item.getByRole("switch", { name: "Enable Overhead Panel" }),
      ).toBeVisible()
      await expect(
        item.getByRole("button", { name: "Update firmware" }),
      ).toHaveCount(0)
      await item.getByRole("button", { name: "Try again" }).click()
      const commands = await mobiFlightPage.getTrackedCommands()
      const command = commands?.pop()
      expect(command?.key).toBe("CommandControllerAction")
      expect(command?.payload).toEqual({
        action: "retryFirmwareJob",
        serial: "SN-OVERHEAD",
      })
    })
  })

  test("Controller Management - Details show the progress and failure of a firmware job", async ({
    controllerManagementPage,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoDetailsPage("SN-OVERHEAD")
    await mobiFlightPage.trackCommand("CommandControllerAction")
    const details = controllerManagementPage.getDetailsSection()

    await test.step("Show the progress instead of the update button", async () => {
      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: false,
      })
      await expect(
        details.getByRole("progressbar", { name: "Overhead Panel" }),
      ).toHaveAttribute("aria-valuetext", "Step 1 of 1 · updating the firmware")
      await expect(
        details.getByRole("button", { name: "Update firmware" }),
      ).toHaveCount(0)
    })

    await test.step("Name the failed step and try again", async () => {
      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UpdateFirmware",
        StepNumber: 1,
        StepCount: 1,
        Failed: true,
      })
      await expect(details.getByRole("definition")).toContainText([
        "2.5.1Updating the firmware failed.Try again",
      ])
      await details.getByRole("button", { name: "Try again" }).click()
      const commands = await mobiFlightPage.getTrackedCommands()
      const command = commands?.pop()
      expect(command?.key).toBe("CommandControllerAction")
      expect(command?.payload).toEqual({
        action: "retryFirmwareJob",
        serial: "SN-OVERHEAD",
      })
    })

    await test.step("Try again after the device configuration failed to upload", async () => {
      await controllerManagementPage.initWithOutputControllers({
        Serial: "SN-OVERHEAD",
        Name: "Overhead Panel",
        Step: "UploadDeviceConfiguration",
        StepNumber: 2,
        StepCount: 2,
        Failed: true,
      })
      await expect(details.getByRole("definition")).toContainText([
        "2.5.1Uploading the device configuration failed.Try again",
      ])
      await details.getByRole("button", { name: "Try again" }).click()
      const command = (await mobiFlightPage.getTrackedCommands())?.pop()
      expect(command?.payload).toEqual({
        action: "retryFirmwareJob",
        serial: "SN-OVERHEAD",
      })
    })
  })

  test("Controller Management - Details show the USB vendor and product id", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.initWithOutputControllers()
    const details = controllerManagementPage.getDetailsSection()

    await test.step("Show the ids of a MobiFlight controller", async () => {
      await page.getByRole("link", { name: "Overhead Panel" }).click()
      await expect(details.getByRole("term")).toContainText(["VID / PID"])
      await expect(details.getByRole("definition")).toContainText([
        "2341 / 0042",
      ])
    })

    await test.step("Show the ids of an HID controller", async () => {
      await page.getByRole("link", { name: "Throttle" }).click()
      await expect(details.getByRole("definition")).toContainText([
        "06A3 / 0C2D",
      ])
    })

    await test.step("Show no ids when the controller has none, e.g. MIDI", async () => {
      await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
      await page.getByRole("link", { name: "X-TOUCH MINI" }).click()
      await expect(
        page.getByRole("heading", { name: "X-TOUCH MINI" }),
      ).toBeVisible()
      await expect(details.getByRole("term")).not.toContainText(["VID / PID"])
    })
  })

  test("Controller Management - Details remove a disconnected controller after confirming", async ({
    controllerManagementPage,
    page,
  }) => {
    const { mobiFlightPage } = controllerManagementPage
    await controllerManagementPage.gotoPage()
    await mobiFlightPage.trackCommand("CommandRemoveController")
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()
    const removeButton = page.getByRole("button", {
      name: "Remove",
      exact: true,
    })
    const dialog = page.getByRole("dialog")

    await test.step("Offer no removal for a connected controller", async () => {
      await page.getByRole("link", { name: "BU0836 Interface" }).click()
      await expect(
        page.getByRole("heading", { name: "BU0836 Interface" }),
      ).toBeVisible()
      await expect(removeButton).toHaveCount(0)
    })

    await test.step("Ask before removing a disconnected controller", async () => {
      await page.getByRole("link", { name: "X-TOUCH MINI" }).click()
      await removeButton.click()
      await expect(dialog).toContainText("Remove this controller?")
      await expect(dialog).toContainText(
        "We won’t show this controller anymore until you connect it again.",
      )
    })

    await test.step("Keep the controller when cancelling", async () => {
      await dialog.getByRole("button", { name: "Cancel" }).click()
      await expect(dialog).toHaveCount(0)
      expect(await mobiFlightPage.getTrackedCommands()).toHaveLength(0)
    })

    await test.step("Remove the controller and close its details", async () => {
      await removeButton.click()
      await dialog.getByRole("button", { name: "Remove", exact: true }).click()
      await expect(page).toHaveURL(/\/controllers$/)
      const commands = (await mobiFlightPage.getTrackedCommands()) ?? []
      expect(commands).toHaveLength(1)
      expect((commands[0] as CommandRemoveController).payload.Serial).toBe(
        "MI-disconnected-1",
      )
    })
  })

  test("Controller Management - Details of a serial port show its port instead of a serial", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoDetailsPage("PORT-COM7")
    await controllerManagementPage.initWithDisabledAndDisconnectedControllers()

    await expect(
      page.getByRole("heading", { name: "Arduino Pro Micro" }),
    ).toBeVisible()

    const details = controllerManagementPage.getDetailsSection()
    await expect(details.getByRole("term")).toHaveText([
      "Type",
      "Port",
      "Enabled",
      "Status",
    ])
    await expect(details.getByRole("definition")).toHaveText([
      "Compatible controller",
      "COM7",
      "",
      "Detected",
    ])
    // compatible controllers have no devices until they get the MobiFlight firmware
    await expect(details.getByRole("heading", { name: "Devices" })).toHaveCount(
      0,
    )
  })

  test("Controller Management - Details of an unknown controller show a hint", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoDetailsPage("SN-unknown")

    await expect(
      page.getByRole("heading", { name: "Controller not found" }),
    ).toBeVisible()
    await expect(
      page.getByText("This controller has never been connected to MobiFlight."),
    ).toBeVisible()
  })

  test("Controller Management - Show empty state without controllers", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()

    await expect(page.getByText("No controllers connected.")).toBeVisible()
    await expect(controllerManagementPage.getControllerList()).toHaveCount(0)
  })
})

test.describe("Verify Error Boundary", () => {
  test("Verify Error Boundary controller management", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "controller-management",
    )
    await controllerManagementPage.initWithOutdatedControllers()

    await expect(page.getByTestId("controller-management")).toHaveCount(0)
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Verify Error Boundary controller details", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "controller-details",
      "/SN-GLARE",
    )
    await controllerManagementPage.initWithOutdatedControllers()

    await expect(controllerManagementPage.getDetailsSection()).toHaveCount(0)
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
    // the list keeps working
    await expect(
      controllerManagementPage
        .getControllerItems()
        .filter({ hasText: "Glareshield" }),
    ).toBeVisible()

    // another controller shows its details again
    await page.getByRole("link", { name: "Overhead Panel" }).click()
    await expect(errorFallback).toHaveCount(0)
    await expect(
      page.getByRole("heading", { name: "Overhead Panel" }),
    ).toBeVisible()
  })

  test("Verify Error Boundary device configuration editor", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPageAndTriggerError(
      "device-configuration-editor",
      "/SN-GLARE/edit",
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
      "/SN-GLARE/edit",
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
      "/SN-OVERHEAD/edit",
    )
    await controllerManagementPage.initWithDeviceConfigurations()

    // the device list stays usable
    await expect(page.getByRole("list", { name: "Devices" })).toBeVisible()
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })
})
