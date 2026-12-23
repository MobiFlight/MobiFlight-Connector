import { getDevicePins } from "@/lib/controller"
import { FirmwareDeviceDefaults } from "@/types/defaults"
import {
  BoardPin,
  Controller,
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
  ShiftRegister: { name: "ShiftRegister", limit: "MaxShifters", pinCount: 3 },
  InputShiftRegister: {
    name: "InputShifter",
    limit: "MaxInputShifters",
    pinCount: 3,
  },
  LedModule: { name: "LedModule", limit: "MaxLedSegments", pinCount: 3 },
  Stepper: { name: "Stepper", limit: "MaxSteppers", pinCount: 4 },
} as const satisfies Partial<
  Record<
    FirmwareDevice["Type"],
    { name: string; limit: keyof ModuleLimits; pinCount: number }
  >
>

export type AvailableDeviceType = keyof typeof AVAILABLE_DEVICES

export const isAvailableDeviceType = (
  type: FirmwareDevice["Type"],
): type is AvailableDeviceType => type in AVAILABLE_DEVICES

/** The highest number of devices of this type on the board of the controller */
export const getDeviceLimit = (
  type: AvailableDeviceType,
  controller: Controller | undefined,
) => controller?.ModuleLimits?.[AVAILABLE_DEVICES[type].limit] ?? 0

/** The pins of the board that work for this device type */
export const getSupportedPins = (
  type: FirmwareDevice["Type"],
  pins: BoardPin[],
) => (type === "AnalogInput" ? pins.filter((pin) => pin.isAnalog) : pins)

/** The pins no device uses. An LCD display uses the I2C pins of the board. */
export const getFreePins = (
  pins: BoardPin[],
  devices: FirmwareDevice[],
): BoardPin[] => {
  const usedPins = new Set(devices.flatMap(getDevicePins))
  const usesI2C = devices.some((device) => device.Type === "LcdDisplay")
  return pins.filter(
    (pin) => !usedPins.has(`${pin.Pin}`) && !(usesI2C && pin.isI2C),
  )
}

/** Why no more device of this type can be added; undefined if it can */
export const getAddDeviceProblem = (
  type: AvailableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): "LimitReached" | "NotEnoughPins" | undefined => {
  const count = devices.filter((device) => device.Type === type).length
  if (count >= getDeviceLimit(type, controller)) return "LimitReached"
  const supportedPins = getSupportedPins(type, controller?.Pins ?? [])
  const freePins = getFreePins(supportedPins, devices)
  if (freePins.length < AVAILABLE_DEVICES[type].pinCount) return "NotEnoughPins"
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
  const { name, pinCount } = AVAILABLE_DEVICES[type]
  const supportedPins = getSupportedPins(type, controller?.Pins ?? [])
  const freePins = getFreePins(supportedPins, devices)
  if (freePins.length < pinCount) return undefined
  const pins = freePins.slice(0, pinCount).map((pin) => `${pin.Pin}`)
  return FirmwareDeviceDefaults.createByType(
    type,
    getFreeName(name, devices),
    pins,
  )
}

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
