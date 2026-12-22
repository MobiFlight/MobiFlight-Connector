import { getDevicePins } from "@/lib/controller"
import {
  BoardPin,
  Controller,
  FirmwareDevice,
  ModuleLimits,
} from "@/types/controller"

type AddableDevice = {
  /** The limit in the board definition */
  limit: keyof ModuleLimits
  pinCount: number
  create: (name: string, pins: string[]) => FirmwareDevice
}

/** The device types that can be added, with the settings of a new device */
const ADDABLE_DEVICES = {
  Button: {
    limit: "MaxButtons",
    pinCount: 1,
    create: (Name, [Pin]) => ({ Type: "Button", Name, Pin }),
  },
  Output: {
    limit: "MaxOutputs",
    pinCount: 1,
    create: (Name, [Pin]) => ({ Type: "Output", Name, Pin }),
  },
  Encoder: {
    limit: "MaxEncoders",
    pinCount: 2,
    create: (Name, [PinLeft, PinRight]) => ({
      Type: "Encoder",
      Name,
      PinLeft,
      PinRight,
      EncoderType: "0",
    }),
  },
} as const satisfies Partial<Record<FirmwareDevice["Type"], AddableDevice>>

export type AddableDeviceType = keyof typeof ADDABLE_DEVICES

export const isAddableDeviceType = (
  type: FirmwareDevice["Type"],
): type is AddableDeviceType => type in ADDABLE_DEVICES

/** The highest number of devices of this type on the board of the controller */
export const getDeviceLimit = (
  type: AddableDeviceType,
  controller: Controller | undefined,
) => controller?.ModuleLimits?.[ADDABLE_DEVICES[type].limit] ?? 0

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
  type: AddableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): "LimitReached" | "NotEnoughPins" | undefined => {
  const count = devices.filter((device) => device.Type === type).length
  if (count >= getDeviceLimit(type, controller)) return "LimitReached"
  const freePins = getFreePins(controller?.Pins ?? [], devices)
  if (freePins.length < ADDABLE_DEVICES[type].pinCount) return "NotEnoughPins"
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
  type: AddableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): FirmwareDevice | undefined => {
  const { pinCount, create } = ADDABLE_DEVICES[type]
  const freePins = getFreePins(controller?.Pins ?? [], devices)
  if (freePins.length < pinCount) return undefined
  const pins = freePins.slice(0, pinCount).map((pin) => `${pin.Pin}`)
  return create(getFreeName(type, devices), pins)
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
