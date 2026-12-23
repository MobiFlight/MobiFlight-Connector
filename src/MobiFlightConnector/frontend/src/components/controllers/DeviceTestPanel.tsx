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
  /** Why the device can't be tested; undefined if it can */
  unavailableReason?: string
}

/** Tests the selected device once it is uploaded */
const DeviceTestPanel = ({
  controller,
  device,
  inputState,
  unavailableReason,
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
      {unavailableReason ? (
        <p className="text-muted-foreground text-sm">{unavailableReason}</p>
      ) : isOutput ? (
        <DeviceOutputTest controller={controller} device={device} />
      ) : (
        <DeviceInputTest
          serial={controller.Serial}
          device={device}
          inputState={inputState}
        />
      )}
    </section>
  )
}

export default DeviceTestPanel
