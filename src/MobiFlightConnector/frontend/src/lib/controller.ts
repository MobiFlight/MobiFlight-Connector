import { ControllerType } from "@/types/config"
import messageExchange from "@/lib/messageExchange"
import { CommandControllerAction, CommandMainMenu } from "@/types/commands"
import {
  ConnectionStatus,
  Controller,
  CustomDeviceDefinition,
  FirmwareDevice,
} from "@/types/controller"

/**
 * Derives the controller type from its serial.
 * Serials without a known prefix belong to Arcaze controllers (see SerialNumber.cs).
 * "PORT-" identifies a serial port without MobiFlight firmware, e.g. a compatible board or an ignored port.
 */
export const getControllerType = (serial?: string | null): ControllerType => {
  if (!serial) return "Unknown"
  if (serial.startsWith("PORT-")) return "SerialPort"
  if (serial.includes("SN-")) return "MobiFlight"
  if (serial.includes("JS-")) return "Joystick"
  if (serial.includes("MI-")) return "Midi"
  return "Arcaze"
}

/** Arcaze controllers can't be disabled yet (issue #1694) */
export const canBeDisabled = (serial?: string | null) =>
  ["MobiFlight", "Joystick", "Midi", "SerialPort"].includes(
    getControllerType(serial),
  )

/**
 * The highest value an analog input or axis sends: HID controller axes 0–65535,
 * MobiFlight analog inputs 0–1023, MIDI knobs and faders are scaled to 0–1023 by the backend.
 */
export const getAnalogInputMaxValue = (serial?: string | null) =>
  getControllerType(serial) === "Joystick" ? 65535 : 1023

/** Controllers outside the controller list have no status; they are detected */
export const getConnectionStatus = (
  controller: Partial<Controller>,
): ConnectionStatus => controller.ConnectionStatus ?? "Detected"

/**
 * Whether the controller's firmware job started on this serial. Installing the firmware gives the
 * controller a new serial while the job still runs, so the old serial in the route finds it this way.
 */
export const firmwareJobStartedOn = (
  controller: Partial<Controller>,
  serial: string | undefined,
) => !!controller.FirmwareJob && controller.FirmwareJob.Serial === serial

/**
 * The name the controller list sorts the controller by. Installing or removing the firmware renames the
 * controller, so it keeps the name it had when its firmware job started, as long as it has the job.
 */
export const getNameForSorting = (controller: Partial<Controller>) =>
  controller.FirmwareJob?.Name ?? controller.Name ?? ""

/** What the user can do about the firmware of a controller */
export type FirmwareAction = "Update" | "Install"

export const getFirmwareAction = (
  controller: Partial<Controller>,
): FirmwareAction | undefined => {
  if (controller.Firmware?.UpdateAvailable) return "Update"
  const canInstallFirmware =
    getControllerType(controller.Serial) === "SerialPort" &&
    getConnectionStatus(controller) === "Detected" &&
    controller.Enabled !== false &&
    (controller.FirmwareOptions?.length ?? 0) > 0
  if (canInstallFirmware) return "Install"
  return undefined
}

/** Starts a firmware job that updates the controller to the latest firmware */
export const updateFirmware = (serial: string) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "updateFirmware", serial },
  } as CommandControllerAction)

/** Starts a firmware job that removes the MobiFlight firmware; MobiFlight then forgets the controller */
export const removeFirmware = (serial: string) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "removeFirmware", serial },
  } as CommandControllerAction)

/**
 * Tries the failed firmware job again; the steps that succeeded before are skipped.
 * A failed install starts again in the install drawer.
 */
export const retryFirmwareJob = (serial: string) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "retryFirmwareJob", serial },
  } as CommandControllerAction)

/**
 * Starts a firmware job that installs the firmware with this MobiFlight type
 * on a compatible microcontroller board, then the device configuration, if one is given
 */
export const installFirmware = (
  serial: string,
  mobiFlightType: string,
  deviceConfig?: string,
) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: {
      action: "installFirmware",
      serial,
      mobiFlightType,
      deviceConfig,
    },
  } as CommandControllerAction)

/** Starts a firmware job that replaces all devices on the controller with the given ones */
export const uploadDeviceConfiguration = (
  serial: string,
  devices: FirmwareDevice[],
) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "uploadDeviceConfiguration", serial, devices },
  } as CommandControllerAction)

/** Asks the user for a file; the backend answers with a DeviceConfigurationOpened message */
export const openDeviceConfiguration = (serial: string) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "openDeviceConfiguration", serial },
  } as CommandControllerAction)

/** Asks the user for a file and saves the given devices to it, also the ones that aren't uploaded yet */
export const saveDeviceConfiguration = (
  serial: string,
  devices: FirmwareDevice[],
) =>
  messageExchange.publish({
    key: "CommandControllerAction",
    payload: { action: "saveDeviceConfiguration", serial, devices },
  } as CommandControllerAction)

// Temporary until the firmware is managed in the controller management (issue #1694)
/** Opens the classic controller settings, with the controller selected if a serial is given */
export const openClassicControllerSettings = (serial?: string) =>
  messageExchange.publish({
    key: "CommandMainMenu",
    payload: { action: "extras.serials", options: { serial } },
  } as CommandMainMenu)

// Output shift register pins are stored with this prefix, e.g. "Output 0|Output 3"
const SHIFT_REGISTER_PIN_PREFIX = "Output"

/** The pins of an output shift register as they are stored in a config: "Output 0" … "Output {pinCount - 1}" */
export const getShiftRegisterPins = (pinCount: number) =>
  Array.from(
    { length: pinCount },
    (_, index) => `${SHIFT_REGISTER_PIN_PREFIX} ${index}`,
  )

// The LED module model whose chip select pin is used; TM1637 modules have none
export const LED_MODULE_MODEL_MAX72XX = "0"
// The auto zero pin of a stepper without auto zero
export const STEPPER_NO_AUTO_ZERO_PIN = "0"

/** The address of a device that is connected to the I2C pins of the board; undefined for other devices */
export const getI2CAddress = (
  device: FirmwareDevice,
  definitions: CustomDeviceDefinition[] = [],
): number | undefined => {
  if (device.Type === "LcdDisplay") return device.Address
  if (device.Type !== "CustomDevice") return undefined
  const definition = definitions.find(
    ({ Info }) => Info.Type === device.CustomType,
  )
  // the firmware stores the address in place of the pins
  return definition?.Config.I2C?.Enabled
    ? Number(device.ConfiguredPins[0])
    : undefined
}

/**
 * The pins a device of the device configuration uses, in the order of its fields. Same rules as the classic
 * controller settings. An I2C device uses the I2C pins of the board, which aren't part of the device.
 */
export const getDevicePins = (
  device: FirmwareDevice,
  definitions: CustomDeviceDefinition[] = [],
): string[] => {
  if (getI2CAddress(device, definitions) !== undefined) return []

  switch (device.Type) {
    case "Button":
    case "AnalogInput":
    case "Output":
      return [device.Pin]
    case "Encoder":
      return [device.PinLeft, device.PinRight]
    case "InputShiftRegister":
    case "ShiftRegister":
      return [device.LatchPin, device.ClockPin, device.DataPin]
    case "InputMultiplexer":
      return [device.DataPin, ...device.Selector.PinSx]
    case "LedModule":
      return device.ModelType === LED_MODULE_MODEL_MAX72XX &&
        device.ClsPin !== ""
        ? [device.DinPin, device.ClsPin, device.ClkPin]
        : [device.DinPin, device.ClkPin]
    case "Stepper": {
      // in driver mode, pins 3 and 4 repeat pins 1 and 2
      const pins = [
        ...new Set([device.Pin1, device.Pin2, device.Pin3, device.Pin4]),
      ]
      return device.BtnPin === STEPPER_NO_AUTO_ZERO_PIN
        ? pins
        : [...pins, device.BtnPin]
    }
    case "Servo":
      return [device.DataPin]
    case "CustomDevice":
      return device.ConfiguredPins.filter((pin) => pin !== "")
    case "LcdDisplay":
      return []
  }
}

/** An I2C address as it is usually written, e.g. "0x27" */
export const formatI2CAddress = (address: number) =>
  `0x${address.toString(16).toUpperCase().padStart(2, "0")}`
