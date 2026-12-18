import { test, expect } from "./fixtures"
import { CommandWatchController } from "@/types/commands"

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
        "Status",
        "Devices",
      ])
      await expect(details.getByRole("definition")).toHaveText([
        "HID controller",
        "JS-87654321",
        "Detected",
        "7",
      ])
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
      ).toHaveText(["AP Display - HDG"])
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
      ).toHaveText([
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

    await test.step("Count every pin as a device", async () => {
      await expect(
        controllerManagementPage.getDetailsSection().getByRole("definition"),
      ).toHaveText(["MobiFlight", "SN-ANNUNCIATOR", "Detected", "25"])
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

    await test.step("Show no bar before the first move", async () => {
      await expect(page.getByRole("progressbar")).toHaveCount(0)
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
      "Status",
      "Devices",
    ])
    await expect(details.getByRole("definition")).toHaveText([
      "Compatible controller",
      "COM7",
      "Detected",
      "0",
    ])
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
