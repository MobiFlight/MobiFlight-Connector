import { getDevicePins } from "@/lib/controller"
import {
  BoardPin,
  Controller,
  FirmwareDevice,
  ModuleLimits,
} from "@/types/controller"
import { isEqual } from "lodash-es"

/** The limit in the board definition of each device type that can be added */
const DEVICE_LIMITS = {
  Button: "MaxButtons",
  Output: "MaxOutputs",
} as const satisfies Partial<Record<FirmwareDevice["Type"], keyof ModuleLimits>>

/** A device in the edit view */
export type EditedDevice = {
  device: FirmwareDevice
  /** The device as the controller has it; undefined for a new device */
  original?: FirmwareDevice
  /** The device stays in the list until the removal is uploaded */
  isRemoved?: boolean
}

/** What the user did with the device since the last upload; undefined if nothing */
export const getDeviceChange = ({
  device,
  original,
  isRemoved,
}: EditedDevice): "New" | "Changed" | "Removed" | undefined => {
  if (isRemoved) return "Removed"
  if (!original) return "New"
  return isEqual(device, original) ? undefined : "Changed"
}

/** Marks the device as removed; a new device goes away completely, because the controller never had it */
export const removeDevice = (devices: EditedDevice[], index: number) =>
  devices[index].original
    ? devices.map((edited, i) =>
        i === index ? { ...edited, isRemoved: true } : edited,
      )
    : devices.filter((_, i) => i !== index)

export type AddableDeviceType = keyof typeof DEVICE_LIMITS

export const isAddableDeviceType = (
  type: FirmwareDevice["Type"],
): type is AddableDeviceType => type in DEVICE_LIMITS

/** The highest number of devices of this type on the board of the controller */
export const getDeviceLimit = (
  type: AddableDeviceType,
  controller: Controller | undefined,
) => controller?.ModuleLimits?.[DEVICE_LIMITS[type]] ?? 0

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
): "LimitReached" | "NoFreePin" | undefined => {
  const count = devices.filter((device) => device.Type === type).length
  if (count >= getDeviceLimit(type, controller)) return "LimitReached"
  if (getFreePins(controller?.Pins ?? [], devices).length === 0)
    return "NoFreePin"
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

/** A new device with a free name and the first free pin */
export const createDevice = (
  type: AddableDeviceType,
  controller: Controller | undefined,
  devices: FirmwareDevice[],
): FirmwareDevice | undefined => {
  const [pin] = getFreePins(controller?.Pins ?? [], devices)
  if (!pin) return undefined
  return { Type: type, Name: getFreeName(type, devices), Pin: `${pin.Pin}` }
}
