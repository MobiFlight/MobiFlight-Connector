import DeviceInputEvent from "@/components/controllers/DeviceInputEvent"
import { Button } from "@/components/ui/button"
import { DeviceInputState } from "@/lib/hooks/useInputEvents"
import { FirmwareDevice } from "@/types/controller"
import { IconFlask } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

type DeviceInputTestProps = {
  /** The serial of the controller */
  serial: string
  device: FirmwareDevice
  /** The last event of the device; undefined before the first one */
  inputState?: DeviceInputState
  /** Whether there are changes that have to be uploaded before the test */
  hasChanges: boolean
  disabled: boolean
  /** Uploads all changes */
  onApply: () => void
}

/** Shows the last event of an input device, once its changes are uploaded */
const DeviceInputTest = ({
  serial,
  device,
  inputState,
  hasChanges,
  disabled,
  onApply,
}: DeviceInputTestProps) => {
  const { t } = useTranslation("controller-management")

  if (hasChanges)
    return (
      <Button
        variant="outline"
        className="self-start"
        disabled={disabled}
        onClick={onApply}
      >
        <IconFlask className="stroke-sky-600" />
        {t("ControllerManagement.DeviceConfiguration.Test.ApplyAndTest")}
      </Button>
    )

  return inputState ? (
    <div className="flex h-5 flex-row items-center gap-3">
      <DeviceInputEvent
        serial={serial}
        device={device}
        inputState={inputState}
      />
    </div>
  ) : (
    <p className="text-muted-foreground text-sm">
      {t("ControllerManagement.DeviceConfiguration.Test.InputHint")}
    </p>
  )
}

export default DeviceInputTest
