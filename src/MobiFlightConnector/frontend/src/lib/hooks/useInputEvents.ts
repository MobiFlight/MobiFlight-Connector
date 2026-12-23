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
  /** Which input of an input shift register or multiplexer it was, e.g. "3" for "Lights:3" */
  channel?: string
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
 * and returns the last event per device name. With groupChannels, all inputs of an input shift register
 * or multiplexer share one entry: "Lights:3" is found under "Lights".
 */
export const useInputEvents = (
  serial: string | undefined,
  enabled: boolean,
  groupChannels = false,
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

    const [firmwareDeviceName, channel] = inputEvent.DeviceName.split(":")
    const deviceName = groupChannels
      ? firmwareDeviceName
      : inputEvent.DeviceName
    setInputStates((states) => ({
      ...states,
      [deviceName]: {
        event: inputEvent.Event,
        value: inputEvent.Value,
        channel,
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
