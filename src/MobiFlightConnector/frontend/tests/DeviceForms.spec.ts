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
      const getCommands = async () =>
        (await mobiFlightPage.getTrackedCommands()) ?? []
      const previousCount = (await getCommands()).length
      await page.getByRole("button", { name: "Apply changes" }).click()
      await expect
        .poll(async () => (await getCommands()).length)
        .toBe(previousCount + 1)
      const command = (await getCommands()).pop()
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
      await expect(name).toHaveValue("Output Shift Register")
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
          Name: "Output Shift Register",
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
      await expect(name).toHaveValue("Input Shift Register")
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
          Name: "Input Shift Register",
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
      await expect(name).toHaveValue("7-Segment Display")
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
          Name: "7-Segment Display",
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
      await page.getByRole("button", { name: "7-Segment Display" }).click()
      await displayType.click()
      await expect(page.getByRole("option", { name: "MAX7219" })).toBeDisabled()
    })
  })

  test("Device form edits a stepper", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Overhead Panel",
    )
    const pins = [1, 2, 3, 4].map((number) =>
      page.getByLabel(`Pin ${number}`, { exact: true }),
    )
    const [pin1, pin2, pin3, pin4] = pins
    const autoZeroPin = page.getByLabel("Auto zero pin")
    const preset = page.getByLabel("Preset")
    const mode = page.getByLabel("Mode", { exact: true })
    const backlash = page.getByLabel("Backlash")
    const speed = page.getByLabel("Speed")
    const acceleration = page.getByLabel("Acceleration")
    const stepsPerRevolution = page.getByLabel("Steps per revolution")
    const swapButton = page.getByRole("button", { name: "Swap direction" })

    await test.step("Add a stepper with the first free pins", async () => {
      // the board has only 3 free pins
      await page.getByRole("button", { name: "Remove" }).click()
      await expect(name).toHaveValue("Heading knob")
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Stepper/ }).click()
      await expect(name).toHaveValue("Stepper")
      await expect(pin1).toHaveText("22")
      await expect(pin2).toHaveText("23")
      await expect(pin3).toHaveText("A0")
      await expect(pin4).toHaveText("A1")
      await expect(autoZeroPin).toHaveText("None")
      await expect(preset).toHaveText("28BYJ, half-step mode (recommended)")
      await expect(mode).toHaveText("Half-step mode")
      await expect(backlash).toHaveValue("6")
    })

    await test.step("Swap the direction", async () => {
      await swapButton.click()
      await expect(pin1).toHaveText("23")
      await expect(pin2).toHaveText("22")
      await expect(pin3).toHaveText("A1")
      await expect(pin4).toHaveText("A0")
    })

    await test.step("Take over the mode and backlash of a preset", async () => {
      await preset.click()
      await page.getByRole("option", { name: "28BYJ, full-step" }).click()
      await expect(mode).toHaveText("Full-step mode")
      await expect(mode).toBeDisabled()
      await expect(backlash).toHaveValue("3")
      await expect(backlash).toBeDisabled()
    })

    await test.step("Show the speed, acceleration and steps of a preset", async () => {
      await expect(speed).toHaveValue("467")
      await expect(acceleration).toHaveValue("800")
      await expect(stepsPerRevolution).toHaveValue("2040")
    })

    await test.step("Change the mode and backlash of a custom stepper", async () => {
      await preset.click()
      await page.getByRole("option", { name: "Custom stepper" }).click()
      await expect(backlash).toHaveValue("3")
      await expect(speed).toHaveValue("400")
      await expect(speed).toBeDisabled()
      await backlash.fill("300")
      await expect(backlash).toHaveValue("127")
      await backlash.fill("12")
      await page.getByRole("switch", { name: /^Turn off the stepper/ }).click()
      expect((await applyChanges()).slice(5)).toEqual([
        {
          Type: "Stepper",
          Name: "Stepper",
          Pin1: "23",
          Pin2: "22",
          Pin3: "55",
          Pin4: "54",
          BtnPin: "0",
          Mode: 0,
          Backlash: 12,
          Deactivate: true,
          Profile: 255,
        },
      ])
    })

    await test.step("Use only two pins for a driver", async () => {
      await mode.click()
      await page.getByRole("option", { name: "Driver" }).click()
      await expect(pin3).toHaveCount(0)
      await expect(pin4).toHaveCount(0)
      // step and direction pins can't be swapped
      await expect(swapButton).toHaveCount(0)
      await pin1.click()
      await page.getByRole("option", { name: "A0" }).click()
      await expect(pin1).toHaveText("A0")
      expect((await applyChanges()).slice(5)).toMatchObject([
        { Pin1: "54", Pin2: "22", Pin3: "54", Pin4: "22", Mode: 2 },
      ])
    })

    await test.step("Grey out the other modes when their pins are not free", async () => {
      await autoZeroPin.click()
      await page.getByRole("option", { name: "A1" }).click()
      await expect(autoZeroPin).toHaveText("A1")
      await mode.click()
      await expect(
        page.getByRole("option", { name: "Half-step mode" }),
      ).toBeDisabled()
      await page.keyboard.press("Escape")
    })

    await test.step("Turn auto zero off again and use the free pins", async () => {
      await autoZeroPin.click()
      await page.getByRole("option", { name: "None" }).click()
      await expect(autoZeroPin).toHaveText("None")
      await mode.click()
      await page.getByRole("option", { name: "Half-step mode" }).click()
      await expect(pin3).toHaveText("23")
      await expect(pin4).toHaveText("A1")
    })
  })

  test("Device form edits an LCD display", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Overhead Panel",
    )
    const address = page.getByLabel("Address")
    const columns = page.getByLabel("Columns")
    const lines = page.getByLabel("Lines")

    await test.step("Add a second LCD display on the same I2C pins", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^LCD Display/ }).click()
      await expect(name).toHaveValue("LCD Display")
      await expect(address).toHaveText("0x27")
      await expect(columns).toHaveValue("16")
      await expect(lines).toHaveValue("2")
    })

    await test.step("Change the address and the size", async () => {
      await address.click()
      await expect(page.getByRole("option")).toHaveCount(16)
      await page.getByRole("option", { name: "0x3F" }).click()
      await expect(address).toHaveText("0x3F")
      await columns.fill("20")
      await lines.fill("4")
      expect((await applyChanges()).slice(6)).toEqual([
        {
          Type: "LcdDisplay",
          Name: "LCD Display",
          Address: 63,
          Cols: 20,
          Lines: 4,
        },
      ])
    })

    await test.step("Grey out the type when another device uses an I2C pin", async () => {
      const removeButton = page.getByRole("button", { name: "Remove" })
      await removeButton.click()
      await expect(name).toHaveValue("Switches")
      await page.getByRole("button", { name: "Altimeter display" }).click()
      await expect(name).toHaveValue("Altimeter display")
      await removeButton.click()
      await expect(name).toHaveValue("Flaps gauge")
      let drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Button/ }).click()
      await expect(page.getByLabel("Pin", { exact: true })).toHaveText("20")
      drawer = await openAddDevice()
      await expect(
        drawer.getByRole("button", {
          name: "LCD Display Other devices use the I2C pins",
        }),
      ).toBeDisabled()
      await page.keyboard.press("Escape")
    })

    await test.step("Grey out the type on a board without I2C pins", async () => {
      await page.getByRole("button", { name: "Discard changes" }).click()
      await page.getByRole("button", { name: "Go back" }).click()
      await page.getByRole("link", { name: "Radio Panel" }).click()
      await page
        .getByRole("link", { name: "Edit device configuration" })
        .click()
      const drawer = await openAddDevice()
      await expect(
        drawer.getByRole("button", {
          name: "LCD Display This board has no I2C pins",
        }),
      ).toBeDisabled()
    })
  })

  test("Device form edits an input multiplexer", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Overhead Panel",
    )
    const dataPin = page.getByLabel("Data pin")
    const selectPin0 = page.getByLabel("Select pin S0")
    const multiplexerType = page.getByLabel("Multiplexer type")
    const removeButton = page.getByRole("button", { name: "Remove" })

    await test.step("Add a second multiplexer with the select pins of the first one", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Input Multiplexer/ }).click()
      await expect(name).toHaveValue("Input Multiplexer")
      await expect(dataPin).toHaveText("23")
      await expect(multiplexerType).toHaveText("16-bit (74x4067)")
    })

    await test.step("Change a select pin for all multiplexers", async () => {
      await selectPin0.click()
      await page.getByRole("option", { name: "A0" }).click()
      await expect(selectPin0).toHaveText("A0")
      await multiplexerType.click()
      await page.getByRole("option", { name: "8-bit" }).click()
      await expect(multiplexerType).toHaveText("8-bit (74x4051)")
      expect((await applyChanges()).slice(5)).toEqual([
        {
          Type: "InputMultiplexer",
          Name: "Switches",
          DataPin: "44",
          NumBytes: "2",
          Selector: { PinSx: ["54", "46", "47", "48"] },
        },
        {
          Type: "InputMultiplexer",
          Name: "Input Multiplexer",
          DataPin: "23",
          NumBytes: "1",
          Selector: { PinSx: ["54", "46", "47", "48"] },
        },
      ])
    })

    await test.step("Keep the select pins in use until the last multiplexer is removed", async () => {
      await removeButton.click()
      await expect(name).toHaveValue("Switches")
      await expect(selectPin0).toHaveText("A0")
      await removeButton.click()
      await expect(name).toHaveValue("Flaps gauge")
      const drawer = await openAddDevice()
      // the first multiplexer needs 5 pins, and only 3 are free
      await expect(
        drawer.getByRole("button", {
          name: "Input Multiplexer There are not enough free pins left",
        }),
      ).toBeDisabled()
      await page.keyboard.press("Escape")
    })

    await test.step("Add the first multiplexer with the first free pins", async () => {
      // removing the button and the stepper frees 3 more pins
      await removeButton.click()
      await expect(name).toHaveValue("Altimeter display")
      await page.getByRole("button", { name: "Battery master" }).click()
      await expect(name).toHaveValue("Battery master")
      await removeButton.click()
      await expect(name).toHaveValue("Heading knob")
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Input Multiplexer/ }).click()
      await expect(name).toHaveValue("Input Multiplexer")
      await expect(selectPin0).toHaveText("2")
      await expect(page.getByLabel("Select pin S3")).toHaveText("23")
      await expect(dataPin).toHaveText("A0")
    })
  })

  test("Device form edits a custom device with pins", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Overhead Panel",
    )
    const dataPin = page.getByLabel("Data", { exact: true })
    const csPin = page.getByLabel("CS", { exact: true })

    await test.step("Add a custom device with a pin for every label of its definition", async () => {
      const drawer = await openAddDevice()
      await drawer
        .getByRole("region", { name: "Custom devices" })
        .getByRole("button", { name: "Kav's FCU LCD" })
        .click()
      await expect(name).toHaveValue("Kav's FCU LCD")
      await expect(dataPin).toHaveText("23")
      await expect(page.getByLabel("CLK", { exact: true })).toHaveText("A0")
      await expect(csPin).toHaveText("A1")
      await expect(page.getByLabel("Address")).toHaveCount(0)
      await expect(page.getByLabel("Additional settings")).toHaveCount(0)
    })

    await test.step("Grey out a custom device when not enough pins are free", async () => {
      const drawer = await openAddDevice()
      await expect(
        drawer.getByRole("button", {
          name: "Kav's FCU LCD There are not enough free pins left",
        }),
      ).toBeDisabled()
      await page.keyboard.press("Escape")
    })

    await test.step("Change a pin and upload the custom device", async () => {
      // frees pin 22
      await page.getByRole("button", { name: "Battery master" }).click()
      await expect(name).toHaveValue("Battery master")
      await page.getByRole("button", { name: "Remove" }).click()
      await expect(name).toHaveValue("Heading knob")
      await page.getByRole("button", { name: "Kav's FCU LCD" }).click()
      await expect(name).toHaveValue("Kav's FCU LCD")
      await csPin.click()
      await page.getByRole("option", { name: "22" }).click()
      await expect(csPin).toHaveText("22")
      expect((await applyChanges()).slice(5)).toEqual([
        {
          Type: "CustomDevice",
          Name: "Kav's FCU LCD",
          CustomType: "KAV_FCU",
          ConfiguredPins: ["23", "54", "22"],
          Config: "",
        },
      ])
    })
  })

  test("Device form edits a custom device with an I2C address", async ({
    controllerManagementPage,
    page,
  }) => {
    const { name, openAddDevice, applyChanges } = await openDeviceConfiguration(
      controllerManagementPage,
      "Overhead Panel",
    )
    const address = page.getByLabel("Address")
    const additionalSettings = page.getByLabel("Additional settings")
    const row = page
      .getByRole("list", { name: "Devices" })
      .getByRole("listitem")
      .last()

    await test.step("Add a custom device with its first address", async () => {
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /Generic I2C/ }).click()
      await expect(name).toHaveValue("MobiFlight Generic I2C")
      await expect(address).toHaveText("0x27")
      await expect(additionalSettings).toHaveValue("1")
      // the address, not a pin number
      await expect(row).toHaveText(/0x27$/)
    })

    await test.step("Change the address and the additional settings", async () => {
      await address.click()
      await page.getByRole("option", { name: "0x26" }).click()
      await expect(address).toHaveText("0x26")
      await additionalSettings.fill("2")
      expect((await applyChanges()).slice(6)).toEqual([
        {
          Type: "CustomDevice",
          Name: "MobiFlight Generic I2C",
          CustomType: "MOBIFLIGHT_GENERICI2C",
          ConfiguredPins: ["38"],
          Config: "2",
        },
      ])
    })

    await test.step("Keep the I2C pins in use without the LCD display", async () => {
      await page.getByRole("button", { name: "Altimeter display" }).click()
      await expect(name).toHaveValue("Altimeter display")
      await page.getByRole("button", { name: "Remove" }).click()
      await expect(name).toHaveValue("Flaps gauge")
      const drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /^Button/ }).click()
      await expect(page.getByLabel("Pin", { exact: true })).toHaveText("23")
    })

    await test.step("Grey out all custom devices when their limit is reached", async () => {
      let drawer = await openAddDevice()
      await drawer.getByRole("button", { name: /Generic I2C/ }).click()
      await expect(name).toHaveValue("MobiFlight Generic I2C 1")
      drawer = await openAddDevice()
      const customDevices = drawer.getByRole("region", {
        name: "Custom devices",
      })
      await expect(
        customDevices.getByRole("button", {
          name: /You have reached the limit of 2 for this board/,
        }),
      ).toHaveCount(2)
    })
  })
})
