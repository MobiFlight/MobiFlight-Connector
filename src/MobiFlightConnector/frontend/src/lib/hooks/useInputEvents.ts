import { useAppMessage } from "@/lib/hooks/appMessage"
import messageExchange from "@/lib/messageExchange"
import { CommandWatchController } from "@/types/commands"
import { InputEvent } from "@/types/messages"
import { useEffect, useRef, useState } from "react"

/** How long a device stays highlighted after its last event, before it fades out */
export const INPUT_HIGHLIGHT_MS = 150

export type DeviceInputState = {
  /** The event of a button or encoder, e.g. PRESS or LEFT_FAST */
  event: string | null
  /** The raw value; the position of an analog input or axis */
  value: number
  /** True for a short moment after each event */
  active: boolean
}

const watchController = (serial: string) =>
  messageExchange.publish({
    key: "CommandWatchController",
    payload: { serial },
  } as CommandWatchController)

/**
 * Asks the backend for the input events of one controller while enabled,
 * and returns the last event per device name.
 */
export const useInputEvents = (
  serial: string | undefined,
  enabled: boolean,
) => {
  const [inputStates, setInputStates] = useState<
    Record<string, DeviceInputState>
  >({})
  const highlightTimers = useRef(new Map<string, number>())

  useEffect(() => {
    if (!serial || !enabled) return
    const timers = highlightTimers.current
    watchController(serial)
    return () => {
      watchController("")
      timers.forEach((timer) => window.clearTimeout(timer))
      timers.clear()
      setInputStates({})
    }
  }, [serial, enabled])

  useAppMessage("InputEvent", (message) => {
    const inputEvent = message.payload as InputEvent
    if (!enabled || inputEvent.Serial !== serial) return

    const deviceName = inputEvent.DeviceName
    setInputStates((states) => ({
      ...states,
      [deviceName]: {
        event: inputEvent.Event,
        value: inputEvent.Value,
        active: true,
      },
    }))

    const timers = highlightTimers.current
    window.clearTimeout(timers.get(deviceName))
    timers.set(
      deviceName,
      window.setTimeout(() => {
        timers.delete(deviceName)
        setInputStates((states) =>
          states[deviceName]
            ? {
                ...states,
                [deviceName]: { ...states[deviceName], active: false },
              }
            : states,
        )
      }, INPUT_HIGHLIGHT_MS),
    )
  })

  return inputStates
}
