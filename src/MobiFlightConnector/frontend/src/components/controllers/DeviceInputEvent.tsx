import { Progress } from "@/components/ui/progress"
import { getAnalogInputMaxValue } from "@/lib/controller"
import { DeviceInputState } from "@/lib/hooks/useInputEvents"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

type DeviceInputEventProps = {
  /** The serial of the controller */
  serial: string
  device: FirmwareDevice
  inputState: DeviceInputState
}

/** The last event of an input device, or the position of an analog input */
const DeviceInputEvent = ({
  serial,
  device,
  inputState: { event, channel, value },
}: DeviceInputEventProps) => {
  const { t } = useTranslation("controller-management")
  const eventLabel = event && t(`InputEvent.${event}`, { defaultValue: event })

  return (
    <>
      {device.Type === "AnalogInput" && (
        <Progress
          value={(value / getAnalogInputMaxValue(serial)) * 100}
          className="h-1.5 w-24 shrink-0"
          aria-label={device.Name}
        />
      )}
      {eventLabel && (
        <span className="shrink-0 text-xs">
          {channel ? `${channel} · ${eventLabel}` : eventLabel}
        </span>
      )}
    </>
  )
}

export default DeviceInputEvent
