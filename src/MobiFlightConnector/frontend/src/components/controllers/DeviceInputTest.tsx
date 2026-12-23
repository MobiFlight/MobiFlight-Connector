import DeviceInputEvent from "@/components/controllers/DeviceInputEvent"
import { DeviceInputState } from "@/lib/hooks/useInputEvents"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

type DeviceInputTestProps = {
  /** The serial of the controller */
  serial: string
  device: FirmwareDevice
  /** The last event of the device; undefined before the first one */
  inputState?: DeviceInputState
}

/** Shows the last event of an uploaded input device */
const DeviceInputTest = ({
  serial,
  device,
  inputState,
}: DeviceInputTestProps) => {
  const { t } = useTranslation("controller-management")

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
