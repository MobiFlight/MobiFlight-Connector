import DeviceInputTest from "@/components/controllers/DeviceInputTest"
import DeviceOutputTest from "@/components/controllers/DeviceOutputTest"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { DeviceInputState } from "@/lib/hooks/useInputEvents"
import {
  Controller,
  FirmwareDevice,
  OutputDeviceType,
} from "@/types/controller"
import { OutputDeviceTypes } from "@/types/typesOptions"
import { useTranslation } from "react-i18next"

type DeviceTestPanelProps = {
  controller: Controller
  device: FirmwareDevice
  /** The last event of an input device; undefined before the first one */
  inputState?: DeviceInputState
  /** Whether there are changes that have to be uploaded before the test */
  hasChanges: boolean
  disabled: boolean
  /** Uploads all changes */
  onApply: () => void
}

/** Tests the selected device, and uploads the changes first if there are any */
const DeviceTestPanel = ({
  controller,
  device,
  inputState,
  hasChanges,
  disabled,
  onApply,
}: DeviceTestPanelProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-test-panel")

  const isOutput = OutputDeviceTypes.includes(device.Type as OutputDeviceType)
  const title = t("ControllerManagement.DeviceConfiguration.Test.Title")

  return (
    <section
      aria-label={title}
      className="border-border flex flex-col gap-3 border-t pt-4"
    >
      <h3 className="font-semibold">{title}</h3>
      {isOutput ? (
        <DeviceOutputTest
          controller={controller}
          device={device}
          hasChanges={hasChanges}
          disabled={disabled}
          onApply={onApply}
        />
      ) : (
        <DeviceInputTest
          serial={controller.Serial}
          device={device}
          inputState={inputState}
          hasChanges={hasChanges}
          disabled={disabled}
          onApply={onApply}
        />
      )}
    </section>
  )
}

export default DeviceTestPanel
