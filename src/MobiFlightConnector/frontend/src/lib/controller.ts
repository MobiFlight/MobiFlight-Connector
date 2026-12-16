import { ControllerType } from "@/types/config"
import { ConnectionStatus, Controller } from "@/types/controller"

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

/** Controllers outside the controller list have no status; they are detected */
export const getConnectionStatus = (
  controller: Partial<Controller>,
): ConnectionStatus => controller.ConnectionStatus ?? "Detected"
