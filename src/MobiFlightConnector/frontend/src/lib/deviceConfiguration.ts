import { getDevicePins, getI2CAddress } from "@/lib/controller"
import { FirmwareDeviceDefaults } from "@/types/defaults"
import {
  BoardPin,
  Controller,
  CustomDeviceDefinition,
  FirmwareDevice,
  ModuleLimits,
} from "@/types/controller"

/**
 * The device types that can be added, with the name of a new device,
 * their limit in the board definition and the pins they need
 */
const AVAILABLE_DEVICES = {
  Button: { name: "Button", limit: "MaxButtons", pinCount: 1 },
  Output: { name: "Output", limit: "MaxOutputs", pinCount: 1 },
  Encoder: { name: "Encoder", limit: "MaxEncoders", pinCount: 2 },
  AnalogInput: { name: "Analog Input", limit: "MaxAnalogInputs", pinCount: 1 },
  Servo: { name: "Servo", limit: "MaxServos", pinCount: 1 },
  ShiftRegister: {
    name: "Output Shift Register",
    limit: "MaxShifters",
    pinCount: 3,
  },
  InputShiftRegister: {
    name: "Input Shift Register",
    limit: "MaxInputShifters",
    pinCount: 3,
  },
  LedModule: {
    name: "7-Segment Display",
    limit: "MaxLedSegments",
    pinCount: 3,
  },
  Stepper: { name: "Stepper", limit: "MaxSteppers", pinCount: 4 },
  LcdDisplay: { name: "LCD Display", limit: "MaxLcdI2C", pinCount: 0 },
  InputMultiplexer: {
    name: "Input Multiplexer",
    limit: "MaxInputMultiplexer",
    pinCount: 5,
  },
} as const satisfies Partial<
  Record<
    FirmwareDevice["Type"],
    { name: string; limit: keyof ModuleLimits; pinCount: number }
  >
>

export type AvailableDeviceType = keyof typeof AVAILABLE_DEVICES

/** The highest number of devices of this type on the board of the controller */
export const getDeviceLimit = (
  type: AvailableDeviceType,
  controller: Controller | undefined,
) => controller?.ModuleLimits?.[AVAILABLE_DEVICES[type].limit] ?? 0

/** The highest number of custom devices, of all their types together, on the board of the controller */
export const getCustomDeviceLimit = (controller: Controller | undefined) =>
  controller?.ModuleLimits?.MaxCustomDevices ?? 0

/** The pins of the board that work for this device type */
export const getSupportedPins = (
  type: FirmwareDevice["Type"],
  pins: BoardPin[],
) => (type === "AnalogInput" ? pins.filter((pin) => pin.isAnalog) : pins)

/** The pins no device uses. An I2C device, e.g. an LCD display, uses the I2C pins of the board. */
export const getFreePins = (
  pins: BoardPin[],
  devices: FirmwareDevice[],
  definitions?: CustomDeviceDefinition[],
): BoardPin[] => {
  const usedPins = new Set(
    devices.flatMap((device) => getDevicePins(device, definitions)),
  )
  const usesI2C = devices.some(
    (device) => getI2CAddress(device, definitions) !== undefined,
  )
  return pins.filter(
    (pin) => !usedPins.has(`${pin.Pin}`) && !(usesI2C && pin.isI2C),
  )
}

/** The select pins that all multiplexers of the controller share; empty without a multiplexer */
const getSharedSelectPins = (devices: FirmwareDevice[]) =>
  devices.find((device) => device.Type === "InputMultiplexer")?.Selector
    .PinSx ?? []

/** How many free pins a new device needs */
const getRequiredPinCount = (
  type: AvailableDeviceType,
  devices: FirmwareDevice[],
) =>
  type === "InputMultiplexer"
    ? AVAILABLE_DEVICES[type].pinCount - getSharedSelectPins(devices).length
    : AVAILABLE_DEVICES[type].pinCount

/** Several I2C devices can share the I2C pins, but no other device can use them */
const getI2CProblem = (
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): "NoI2CPins" | "I2CPinsUsed" | undefined => {
  const i2cPins = (controller?.Pins ?? []).filter((pin) => pin.isI2C)
  if (i2cPins.length === 0) return "NoI2CPins"
  const usedPins = new Set(
    devices.flatMap((device) =>
      getDevicePins(device, controller?.CustomDeviceDefinitions),
    ),
  )
  if (i2cPins.some((pin) => usedPins.has(`${pin.Pin}`))) return "I2CPinsUsed"
  return undefined
}

export type AddDeviceProblem =
  | "LimitReached"
  | "NotEnoughPins"
  | "NoI2CPins"
  | "I2CPinsUsed"

/** Why no more device of this type can be added; undefined if it can */
export const getAddDeviceProblem = (
  type: AvailableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): AddDeviceProblem | undefined => {
  const count = devices.filter((device) => device.Type === type).length
  if (count >= getDeviceLimit(type, controller)) return "LimitReached"
  if (type === "LcdDisplay") return getI2CProblem(controller, devices)
  const supportedPins = getSupportedPins(type, controller?.Pins ?? [])
  const freePins = getFreePins(
    supportedPins,
    devices,
    controller?.CustomDeviceDefinitions,
  )
  if (freePins.length < getRequiredPinCount(type, devices))
    return "NotEnoughPins"
  return undefined
}

/** Names devices like the classic controller settings: "Button", "Button 1", "Button 2" */
const getFreeName = (name: string, devices: FirmwareDevice[]) => {
  const names = new Set(devices.map((device) => device.Name))
  let freeName = name
  for (let index = 1; names.has(freeName); index++) {
    freeName = `${name} ${index}`
  }
  return freeName
}

/** A new device with a free name and the first free pins */
export const createDevice = (
  type: AvailableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): FirmwareDevice | undefined => {
  const { name } = AVAILABLE_DEVICES[type]
  const pinCount = getRequiredPinCount(type, devices)
  const supportedPins = getSupportedPins(type, controller?.Pins ?? [])
  const freePins = getFreePins(
    supportedPins,
    devices,
    controller?.CustomDeviceDefinitions,
  )
  if (freePins.length < pinCount) return undefined
  const pins = freePins.slice(0, pinCount).map((pin) => `${pin.Pin}`)
  if (type === "InputMultiplexer") pins.unshift(...getSharedSelectPins(devices))
  return FirmwareDeviceDefaults.createByType(
    type,
    getFreeName(name, devices),
    pins,
  )
}

/** Why no more device of this custom type can be added; undefined if it can */
export const getAddCustomDeviceProblem = (
  { Config }: CustomDeviceDefinition,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): AddDeviceProblem | undefined => {
  const count = devices.filter(({ Type }) => Type === "CustomDevice").length
  if (count >= getCustomDeviceLimit(controller)) return "LimitReached"
  if (Config.I2C?.Enabled) return getI2CProblem(controller, devices)
  const freePins = getFreePins(
    controller?.Pins ?? [],
    devices,
    controller?.CustomDeviceDefinitions,
  )
  if (freePins.length < Config.Pins.length) return "NotEnoughPins"
  return undefined
}

/** A new custom device with a free name and the first free pins, or the first address */
export const createCustomDevice = (
  definition: CustomDeviceDefinition,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): FirmwareDevice | undefined => {
  if (getAddCustomDeviceProblem(definition, controller, devices))
    return undefined
  const { Pins, I2C } = definition.Config
  const freePins = getFreePins(
    controller?.Pins ?? [],
    devices,
    controller?.CustomDeviceDefinitions,
  )
  return FirmwareDeviceDefaults.createCustomDevice(
    getFreeName(definition.Info.Label, devices),
    definition,
    I2C?.Enabled
      ? [`${Number(I2C.Addresses[0])}`]
      : freePins.slice(0, Pins.length).map((pin) => `${pin.Pin}`),
  )
}

/** The devices with one of them changed; new select pins apply to all multiplexers */
export const replaceDevice = (
  devices: FirmwareDevice[],
  changedIndex: number,
  changed: FirmwareDevice,
): FirmwareDevice[] =>
  devices.map((device, index) => {
    if (index === changedIndex) return changed
    if (
      device.Type === "InputMultiplexer" &&
      changed.Type === "InputMultiplexer"
    )
      return { ...device, Selector: changed.Selector }
    return device
  })

/** Same rules as MobiFlightModule.IsValidDeviceName: the firmware uses these characters as separators */
export const MAX_DEVICE_NAME_LENGTH = 24
export const RESERVED_NAME_CHARACTERS = [":", ".", ";", ",", "#", "/", "|"]

/** Why the board can't use the name of the device; undefined if it can */
export const getNameProblem = (
  device: FirmwareDevice,
  devices: FirmwareDevice[],
): "Required" | "TooLong" | "ReservedCharacter" | "AlreadyUsed" | undefined => {
  const name = device.Name
  if (name.trim() === "") return "Required"
  if (name.length > MAX_DEVICE_NAME_LENGTH) return "TooLong"
  if (RESERVED_NAME_CHARACTERS.some((character) => name.includes(character)))
    return "ReservedCharacter"
  if (devices.some((other) => other !== device && other.Name === name))
    return "AlreadyUsed"
  return undefined
}
