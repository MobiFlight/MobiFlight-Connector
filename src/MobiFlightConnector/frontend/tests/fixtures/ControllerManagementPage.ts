import {
  Controller,
  ControllerFirmware,
  FirmwareJob,
  FirmwareJobStep,
  FirmwareOption,
} from "@/types/controller"
import { MobiFlightPage } from "./MobiFlightPage"
import connectedControllers from "../data/connectedControllers.testdata.json" with { type: "json" }

/** The firmware MobiFlight can install on an Arduino Mega 2560 */
const megaFirmwareOptions: FirmwareOption[] = [
  {
    MobiFlightType: "MobiFlight Mega",
    FriendlyName: "Arduino Mega 2560",
    Version: "3.1.4",
    PartnerLevel: "Core",
  },
]

export class ControllerManagementPage {
  constructor(public readonly mobiFlightPage: MobiFlightPage) {}

  getPageUrl() {
    return "http://localhost:5173/controllers"
  }

  async gotoPage() {
    await this.mobiFlightPage.page.goto(this.getPageUrl(), {
      waitUntil: "networkidle",
    })
  }

  /**
   * Publishes the test controllers plus one disabled and one disconnected controller,
   * one compatible board without MobiFlight firmware, one ignored port,
   * one port in use by another app and one port that does not respond
   */
  async initWithDisabledAndDisconnectedControllers() {
    const controllers: Partial<Controller>[] = [
      ...(connectedControllers as Partial<Controller>[]),
      {
        Name: "BU0836 Interface",
        Serial: "JS-disabled-1",
        ConnectionStatus: "Detected",
        Enabled: false,
        Devices: [],
      },
      {
        Name: "X-TOUCH MINI",
        Serial: "MI-disconnected-1",
        ConnectionStatus: "Disconnected",
        Enabled: true,
        Devices: [],
      },
      {
        Name: "Arduino Mega 2560",
        Serial: "PORT-COM3",
        Port: "COM3",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [],
        FirmwareOptions: megaFirmwareOptions,
      },
      {
        Name: "Arduino Pro Micro",
        Serial: "PORT-COM7",
        Port: "COM7",
        ConnectionStatus: "Detected",
        Enabled: false,
        Devices: [],
      },
      {
        Name: "Arduino Nano",
        Serial: "PORT-COM9",
        Port: "COM9",
        ConnectionStatus: "Busy",
        Enabled: true,
        Devices: [],
      },
      {
        Name: "Arduino Uno",
        Serial: "PORT-COM11",
        Port: "COM11",
        ConnectionStatus: "NotResponding",
        Enabled: true,
        Devices: [],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /** Publishes one MobiFlight controller with an output and two output shift registers */
  async initWithOutputShiftRegisterController() {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Annunciator Panel",
        Serial: "SN-ANNUNCIATOR",
        ConnectionStatus: "Detected",
        Enabled: true,
        Firmware: {
          Current: "3.1.4",
          Latest: "3.1.4",
          UpdateAvailable: false,
          CanResetBoard: false,
        },
        Devices: [
          {
            Name: "Annunciators",
            Label: "Annunciators",
            Type: "ShiftRegister",
            Capabilities: { Pins: 16 },
          },
          { Name: "Gear Light", Label: "Gear Light", Type: "Output" },
          {
            Name: "Warnings",
            Label: "Warnings",
            Type: "ShiftRegister",
            Capabilities: { Pins: 8 },
          },
        ],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /** Publishes a MobiFlight controller and a HID controller with a button, an encoder and analog inputs */
  async initWithInputControllers() {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Radio Panel",
        Serial: "SN-RADIO",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [
          { Name: "Swap", Label: "Swap", Type: "Button" },
          { Name: "COM1 Freq", Label: "COM1 Freq", Type: "Encoder" },
          { Name: "Volume", Label: "Volume", Type: "AnalogInput" },
        ],
      },
      {
        Name: "Yoke",
        Serial: "JS-YOKE",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [
          { Name: "Swap", Label: "Swap", Type: "Button" },
          { Name: "Axis X", Label: "Axis X", Type: "AnalogInput" },
        ],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes a MobiFlight controller with its device configuration and, if given, its firmware and a firmware
   * job, one without devices, and a HID controller
   */
  async initWithDeviceConfigurations(
    firmware?: ControllerFirmware,
    firmwareJob?: FirmwareJob,
  ) {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Overhead Panel",
        Serial: "SN-OVERHEAD",
        ConnectionStatus: "Detected",
        Enabled: true,
        Firmware: firmware,
        FirmwareJob: firmwareJob,
        Devices: [
          { Name: "Battery master", Label: "Battery master", Type: "Button" },
          {
            Name: "Gear down LED",
            Label: "Gear down LED",
            Type: "Output",
            Capabilities: { Pwm: true },
          },
          {
            Name: "Altimeter display",
            Label: "Altimeter display",
            Type: "LcdDisplay",
            Capabilities: { Rows: 2, Columns: 16 },
          },
        ],
        // 2, 3 and 8 are used, the LCD display uses 20 and 21
        Pins: [
          { Pin: 2, Name: "2", isAnalog: false, isPWM: true, isI2C: false },
          { Pin: 3, Name: "3", isAnalog: false, isPWM: true, isI2C: false },
          { Pin: 8, Name: "8", isAnalog: false, isPWM: true, isI2C: false },
          { Pin: 20, Name: "20", isAnalog: false, isPWM: false, isI2C: true },
          { Pin: 21, Name: "21", isAnalog: false, isPWM: false, isI2C: true },
          { Pin: 22, Name: "22", isAnalog: false, isPWM: false, isI2C: false },
          { Pin: 23, Name: "23", isAnalog: false, isPWM: false, isI2C: false },
          { Pin: 54, Name: "A0", isAnalog: true, isPWM: false, isI2C: false },
          { Pin: 55, Name: "A1", isAnalog: true, isPWM: false, isI2C: false },
        ],
        ModuleLimits: {
          MaxButtons: 68,
          MaxOutputs: 68,
          MaxEncoders: 2,
          MaxAnalogInputs: 16,
          MaxServos: 1,
          MaxShifters: 4,
          MaxInputShifters: 4,
          MaxLedSegments: 4,
          MaxSteppers: 4,
          MaxLcdI2C: 2,
          MaxInputMultiplexer: 4,
          MaxCustomDevices: 2,
        },
        CustomDeviceDefinitions: [
          {
            Info: {
              Label: "Kav's FCU LCD",
              Type: "KAV_FCU",
              Author: "Jak Kav",
            },
            Config: { Pins: ["Data", "CLK", "CS"] },
          },
          {
            Info: {
              Label: "MobiFlight Generic I2C",
              Type: "MOBIFLIGHT_GENERICI2C",
              Author: "Mobiflight",
            },
            Config: {
              Pins: [],
              I2C: { Enabled: true, Addresses: ["0x27", "0x26"] },
              Custom: { Enabled: true, Value: "1" },
            },
          },
        ],
        DeviceConfiguration: {
          ModuleType: "MobiFlight Mega",
          ModuleName: "Overhead Panel",
          Items: [
            { Type: "Button", Name: "Battery master", Pin: "22" },
            {
              Type: "Encoder",
              Name: "Heading knob",
              PinLeft: "31",
              PinRight: "30",
              EncoderType: "0",
            },
            { Type: "Output", Name: "Gear down LED", Pin: "8" },
            {
              Type: "LcdDisplay",
              Name: "Altimeter display",
              Address: 39,
              Cols: 16,
              Lines: 2,
            },
            {
              Type: "Stepper",
              Name: "Flaps gauge",
              Pin1: "2",
              Pin2: "3",
              Pin3: "2",
              Pin4: "3",
              BtnPin: "0",
              Mode: 2,
              Backlash: 0,
              Deactivate: false,
              Profile: 2,
            },
            {
              Type: "InputMultiplexer",
              Name: "Switches",
              DataPin: "44",
              NumBytes: "2",
              Selector: { PinSx: ["45", "46", "47", "48"] },
            },
          ],
        },
      },
      {
        Name: "Radio Panel",
        Serial: "SN-RADIO",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [],
        Pins: [
          { Pin: 2, Name: "2", isAnalog: false, isPWM: true, isI2C: false },
          { Pin: 3, Name: "3", isAnalog: false, isPWM: true, isI2C: false },
          { Pin: 4, Name: "4", isAnalog: false, isPWM: true, isI2C: false },
        ],
        ModuleLimits: {
          MaxButtons: 3,
          MaxOutputs: 1,
          MaxEncoders: 20,
          MaxAnalogInputs: 16,
          MaxServos: 1,
          MaxShifters: 4,
          MaxInputShifters: 4,
          MaxLedSegments: 4,
          MaxSteppers: 4,
          MaxLcdI2C: 2,
          MaxInputMultiplexer: 4,
          MaxCustomDevices: 2,
        },
        DeviceConfiguration: {
          ModuleType: "MobiFlight Mega",
          ModuleName: "Radio Panel",
          Items: [],
        },
      },
      {
        Name: "Yoke",
        Serial: "JS-YOKE",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [{ Name: "Swap", Label: "Swap", Type: "Button" }],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes a MobiFlight controller with one device of every output type and a HID controller with an output.
   * The MobiFlight controller has outdated firmware by default and, if given, a firmware job.
   */
  async initWithOutputControllers(
    firmwareJob?: FirmwareJob,
    firmware: ControllerFirmware = {
      Current: "2.5.1",
      Latest: "3.1.4",
      UpdateAvailable: true,
      CanResetBoard: true,
    },
  ) {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Overhead Panel",
        Serial: "SN-OVERHEAD",
        ConnectionStatus: "Detected",
        Enabled: true,
        Firmware: firmware,
        FirmwareJob: firmwareJob,
        VendorId: "2341",
        ProductId: "0042",
        Devices: [
          { Name: "Beacon", Label: "Beacon", Type: "Output" },
          {
            Name: "Altitude:1",
            Label: "Altitude:1",
            Type: "LedModule",
            Capabilities: { Digits: 8 },
          },
          {
            Name: "Radio LCD",
            Label: "Radio LCD",
            Type: "LcdDisplay",
            Capabilities: { Rows: 2, Columns: 16 },
          },
          { Name: "Flaps", Label: "Flaps", Type: "Servo" },
          {
            Name: "Gauge",
            Label: "Gauge",
            Type: "Stepper",
            Capabilities: {
              Profile: {
                id: 0,
                Mode: 0,
                BacklashCompensation: 0,
                Deactivate: false,
                StepsPerRevolution: 2040,
                Speed: 400,
                Acceleration: 800,
              },
            },
          },
          {
            Name: "Warnings",
            Label: "Warnings",
            Type: "ShiftRegister",
            Capabilities: { Pins: 8 },
          },
          {
            Name: "GNC255",
            Label: "GNC255",
            Type: "CustomDevice",
            Capabilities: {
              MessageTypes: [
                { Id: 1, Label: "Set Frequency", Description: "" },
                { Id: 2, Label: "Set Mode", Description: "" },
              ],
            },
          },
        ],
        DeviceConfiguration: {
          ModuleType: "MobiFlight Mega",
          ModuleName: "Overhead Panel",
          Items: [
            { Type: "Output", Name: "Beacon", Pin: "8" },
            {
              Type: "LedModule",
              Name: "Altitude",
              DinPin: "9",
              ClsPin: "10",
              ClkPin: "11",
              Brightness: 15,
              NumModules: "1",
              ModelType: "0",
            },
            {
              Type: "LcdDisplay",
              Name: "Radio LCD",
              Address: 39,
              Cols: 16,
              Lines: 2,
            },
            { Type: "Servo", Name: "Flaps", DataPin: "12" },
            {
              Type: "Stepper",
              Name: "Gauge",
              Pin1: "22",
              Pin2: "23",
              Pin3: "24",
              Pin4: "25",
              BtnPin: "0",
              Mode: 0,
              Backlash: 0,
              Deactivate: false,
              Profile: 0,
            },
            {
              Type: "ShiftRegister",
              Name: "Warnings",
              LatchPin: "26",
              ClockPin: "27",
              DataPin: "28",
              NumModules: "1",
            },
            {
              Type: "CustomDevice",
              Name: "GNC255",
              CustomType: "MOBIFLIGHT_GNC255",
              ConfiguredPins: ["29", "30", "31"],
              Config: "",
            },
          ],
        },
      },
      {
        Name: "Throttle",
        Serial: "JS-THROTTLE",
        ConnectionStatus: "Detected",
        Enabled: true,
        VendorId: "06A3",
        ProductId: "0C2D",
        Devices: [{ Name: "Gear LED", Label: "Gear LED", Type: "Output" }],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes three MobiFlight controllers with outdated firmware, one that is up to date and a HID controller.
   * The outdated ones get the given firmware jobs.
   */
  async initWithOutdatedControllers(
    firmwareJobs: Record<string, FirmwareJob> = {},
  ) {
    const outdated = {
      Current: "2.5.1",
      Latest: "3.1.4",
      UpdateAvailable: true,
      CanResetBoard: true,
    }
    const controllers: Partial<Controller>[] = [
      { Name: "Overhead Panel", Serial: "SN-OVERHEAD", Firmware: outdated },
      { Name: "Radio Panel", Serial: "SN-RADIO", Firmware: outdated },
      { Name: "Glareshield", Serial: "SN-GLARE", Firmware: outdated },
      {
        Name: "Annunciator Panel",
        Serial: "SN-ANNUNCIATOR",
        Firmware: {
          Current: "3.1.4",
          Latest: "3.1.4",
          UpdateAvailable: false,
          CanResetBoard: false,
        },
      },
      { Name: "Throttle", Serial: "JS-THROTTLE" },
    ].map((controller) => ({
      ...controller,
      ConnectionStatus: "Detected",
      Enabled: true,
      Devices: [],
      FirmwareJob: firmwareJobs[controller.Serial],
    }))
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes a compatible microcontroller board without MobiFlight firmware at COM3 with the firmware MobiFlight can install,
   * and a MobiFlight controller. The microcontroller board has a firmware job, if given.
   */
  async initWithCompatibleBoard(
    firmwareOptions: FirmwareOption[] = megaFirmwareOptions,
    firmwareJob?: FirmwareJob,
  ) {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Arduino Mega 2560",
        Serial: "PORT-COM3",
        Port: "COM3",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [],
        FirmwareOptions: firmwareOptions,
        FirmwareJob: firmwareJob,
      },
      {
        Name: "Radio Panel",
        Serial: "SN-RADIO",
        ConnectionStatus: "Detected",
        Enabled: true,
        Firmware: {
          Current: "3.1.4",
          Latest: "3.1.4",
          UpdateAvailable: false,
          CanResetBoard: false,
        },
        Devices: [],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes a new Raspberry Pico in bootloader mode: it shows up as the USB drive E:\
   * with the firmware for its drive and, if given, a firmware job
   */
  async initWithBoardInBootloaderMode(firmwareJob?: FirmwareJob) {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Raspberry Pico",
        Serial: "PORT-E:\\",
        Port: "E:\\",
        ConnectionStatus: "Detected",
        Enabled: true,
        CanBeDisabled: false,
        Devices: [],
        FirmwareOptions: [
          {
            MobiFlightType: "MobiFlight RaspiPico",
            FriendlyName: "Raspberry Pico",
            Version: "3.1.4",
            PartnerLevel: "Core",
          },
        ],
        FirmwareJob: firmwareJob,
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes what the backend sends once the firmware is installed on the microcontroller board at COM3
   * and the job uploads the device configuration: the microcontroller board as a MobiFlight controller
   * with its new serial, still with the job that started at COM3
   */
  async uploadDeviceConfigurationAfterInstall(failed = false) {
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: {
        Controllers: [
          {
            Name: "MobiFlight Mega",
            Serial: "SN-NEW",
            ConnectionStatus: "Detected",
            Enabled: true,
            Firmware: {
              Current: "3.1.4",
              Latest: "3.1.4",
              UpdateAvailable: false,
              CanResetBoard: true,
            },
            Devices: [],
            FirmwareJob: {
              Serial: "PORT-COM3",
              Name: "Arduino Mega 2560",
              Step: "UploadDeviceConfiguration",
              StepNumber: 2,
              StepCount: 2,
              Failed: failed,
            },
          },
        ],
      },
    })
  }

  /**
   * Publishes the microcontroller board from COM3 after its firmware was installed, as "MobiFlight Mega",
   * next to "Glareshield". It has the install job, if given.
   */
  async initWithControllerInstalledFromCOM3(firmwareJob?: FirmwareJob) {
    const controllers: Partial<Controller>[] = [
      {
        Name: "MobiFlight Mega",
        Serial: "SN-NEW",
        FirmwareJob: firmwareJob,
      },
      { Name: "Glareshield", Serial: "SN-GLARE" },
    ].map((controller) => ({
      ...controller,
      ConnectionStatus: "Detected",
      Enabled: true,
      Devices: [],
      Firmware: {
        Current: "3.1.4",
        Latest: "3.1.4",
        UpdateAvailable: false,
        CanResetBoard: true,
      },
    }))
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /**
   * Publishes what the backend sends once the firmware is installed on the microcontroller board at COM3:
   * the microcontroller board as a MobiFlight controller with its new serial,
   * then the job that finished.
   * Its last step is "UploadDeviceConfiguration" if the install uploaded a device configuration.
   */
  async finishFirmwareInstall(
    step: Extract<
      FirmwareJobStep,
      "InstallFirmware" | "UploadDeviceConfiguration"
    > = "InstallFirmware",
  ) {
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: {
        Controllers: [
          {
            Name: "MobiFlight Mega",
            Serial: "SN-NEW",
            ConnectionStatus: "Detected",
            Enabled: true,
            Firmware: {
              Current: "3.1.4",
              Latest: "3.1.4",
              UpdateAvailable: false,
              CanResetBoard: true,
            },
            Devices: [],
          },
        ],
      },
    })
    await this.mobiFlightPage.publishMessage({
      key: "FirmwareJobFinished",
      payload: {
        Serial: "PORT-COM3",
        ControllerSerial: "SN-NEW",
        Step: step,
      },
    })
  }

  /**
   * Publishes what the backend sends once the firmware is removed from the Overhead Panel at COM5:
   * the microcontroller board as a port without MobiFlight firmware, then the job that finished
   */
  async finishFirmwareRemoval() {
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: {
        Controllers: [
          {
            Name: "Arduino Mega 2560",
            Serial: "PORT-COM5",
            Port: "COM5",
            ConnectionStatus: "Detected",
            Enabled: true,
            Devices: [],
            FirmwareOptions: megaFirmwareOptions,
          },
          {
            Name: "Radio Panel",
            Serial: "SN-RADIO",
            ConnectionStatus: "Detected",
            Enabled: true,
            Devices: [],
          },
        ],
      },
    })
    await this.mobiFlightPage.publishMessage({
      key: "FirmwareJobFinished",
      payload: {
        Serial: "SN-OVERHEAD",
        ControllerSerial: "PORT-COM5",
        Step: "RemoveFirmware",
      },
    })
  }

  /**
   * Publishes what the backend sends once the device configuration of the Overhead Panel is uploaded:
   * the controllers of initWithDeviceConfigurations without a job, then the job that finished
   */
  async finishDeviceConfigurationUpload() {
    await this.initWithDeviceConfigurations()
    await this.mobiFlightPage.publishMessage({
      key: "FirmwareJobFinished",
      payload: {
        Serial: "SN-OVERHEAD",
        ControllerSerial: "SN-OVERHEAD",
        Step: "UploadDeviceConfiguration",
      },
    })
  }

  /** Publishes whether a project runs or is in test mode */
  async updateExecutionState(isRunning: boolean, isTesting: boolean) {
    await this.mobiFlightPage.publishMessage({
      key: "ExecutionState",
      payload: {
        IsRunning: isRunning,
        IsTesting: isTesting,
        RunAvailable: true,
        TestAvailable: true,
      },
    })
  }

  /** Publishes an input event as the backend sends it for the watched controller */
  async publishInputEvent(
    serial: string,
    deviceName: string,
    inputType: string,
    event: string | null,
    value: number,
  ) {
    await this.mobiFlightPage.publishMessage({
      key: "InputEvent",
      payload: {
        Serial: serial,
        DeviceName: deviceName,
        InputType: inputType,
        Event: event,
        Value: value,
      },
    })
  }

  /** The tile of one device in the details */
  getDeviceItem(typeLabel: string, deviceLabel: string) {
    return this.getDeviceList(typeLabel)
      .getByRole("listitem")
      .filter({ hasText: deviceLabel })
  }

  getControllerList() {
    return this.mobiFlightPage.page.getByRole("list", { name: "Controllers" })
  }

  getControllerItems() {
    return this.getControllerList().getByRole("listitem")
  }

  async gotoDetailsPage(serial: string) {
    await this.mobiFlightPage.page.goto(
      `${this.getPageUrl()}/${encodeURIComponent(serial)}`,
      { waitUntil: "networkidle" },
    )
  }

  /** Opens a route of the controller management, e.g. "/SN-1/config", and lets the component with the testid throw */
  async gotoPageAndTriggerError(testid: string, path = "") {
    await this.mobiFlightPage.page.goto(
      `${this.getPageUrl()}${path}?triggerError=true&testid=${testid}`,
      { waitUntil: "networkidle" },
    )
  }

  getInstallDrawer() {
    return this.mobiFlightPage.page.getByTestId("install-firmware-drawer")
  }

  getDetailsSection() {
    return this.mobiFlightPage.page.getByRole("region", { name: "Details" })
  }

  getDevicesSection() {
    return this.mobiFlightPage.page.getByRole("region", { name: "Devices" })
  }

  /** The devices of one type, e.g. "Button" or "LCD Display" */
  getDeviceList(typeLabel: string) {
    return this.getDevicesSection().getByRole("list", {
      name: typeLabel,
      exact: true,
    })
  }
}
