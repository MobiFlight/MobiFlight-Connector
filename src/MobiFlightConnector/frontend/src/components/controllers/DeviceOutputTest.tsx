import TwoStateIcon from "@/components/icons/TwoStateIcon"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { toConnectorValue, toText } from "@/lib/connectorValue"
import { getShiftRegisterPins } from "@/lib/controller"
import { useAppMessage } from "@/lib/hooks/appMessage"
import {
  createDeviceTestItem,
  deviceTestValues,
  useDeviceTest,
} from "@/lib/hooks/useDeviceTest"
import {
  Controller,
  DeviceReference,
  FirmwareDevice,
  OutputDeviceType,
} from "@/types/controller"
import { FirmwareJobFinished } from "@/types/messages"
import { IconFlask, IconPlayerStopFilled } from "@tabler/icons-react"
import { useEffect, useRef, useState } from "react"
import { useTranslation } from "react-i18next"

/** The uploaded output device. A 7-segment display has one per module, the first one is tested */
const findOutput = (controller: Controller, { Name, Type }: FirmwareDevice) =>
  controller.Devices?.find(
    (output) =>
      output.Type === Type &&
      output.Name === (Type === "LedModule" ? `${Name}:1` : Name),
  )

/** Tests all outputs of a shift register at once */
const createTestItem = (controller: Controller, output: DeviceReference) => {
  if (output.Type !== "ShiftRegister")
    return createDeviceTestItem(controller, output)
  const pins = getShiftRegisterPins(output.Capabilities?.Pins ?? 8).join("|")
  return createDeviceTestItem(controller, { ...output, Label: pins }, output)
}

type DeviceOutputTestProps = {
  controller: Controller
  device: FirmwareDevice
  /** Whether there are changes that have to be uploaded before the test */
  hasChanges: boolean
  disabled: boolean
  /** Uploads all changes */
  onApply: () => void
}

/** Shows an editable value on an output device, once its changes are uploaded */
const DeviceOutputTest = ({
  controller,
  device,
  hasChanges,
  disabled,
  onApply,
}: DeviceOutputTestProps) => {
  const { t } = useTranslation("controller-management")
  const { testedDevice, startTest, stopTest } = useDeviceTest(controller.Serial)
  const [value, setValue] = useState(() =>
    toText(deviceTestValues[device.Type as OutputDeviceType]),
  )
  const testAfterUpload = useRef(false)
  const output = findOutput(controller, device)
  const isTesting = testedDevice !== null

  const testValue = () => {
    if (!output) return
    startTest(output.Name, {
      ...createTestItem(controller, output),
      TestValue: toConnectorValue(value),
    })
  }

  const applyAndTest = () => {
    testAfterUpload.current = true
    onApply()
  }

  // The backend sends the uploaded devices before this message
  useAppMessage("FirmwareJobFinished", (message) => {
    const { ControllerSerial, Step } = message.payload as FirmwareJobFinished
    if (
      !testAfterUpload.current ||
      ControllerSerial !== controller.Serial ||
      Step !== "UploadDeviceConfiguration"
    )
      return
    testAfterUpload.current = false
    testValue()
  })

  // A running test would still use the settings from before the change
  useEffect(() => {
    if (hasChanges) stopTest()
  }, [hasChanges, stopTest])

  return (
    <div className="flex flex-row items-end gap-2">
      <div className="flex flex-col gap-2">
        <Label htmlFor="device-test-value">
          {t("ControllerManagement.DeviceConfiguration.Test.Value")}
        </Label>
        <Input
          id="device-test-value"
          className="w-40"
          value={value}
          disabled={disabled}
          onChange={(e) => setValue(e.target.value)}
          // a running test shows the new value once it is complete, not on every keystroke
          onBlur={() => isTesting && testValue()}
        />
      </div>
      {hasChanges ? (
        <Button variant="outline" disabled={disabled} onClick={applyAndTest}>
          <IconFlask className="stroke-sky-600" />
          {t("ControllerManagement.DeviceConfiguration.Test.ApplyAndTest")}
        </Button>
      ) : (
        <Button
          variant="outline"
          disabled={disabled || !output}
          onClick={() => (isTesting ? stopTest() : testValue())}
        >
          <TwoStateIcon
            state={isTesting}
            primaryIcon={IconFlask}
            secondaryIcon={IconPlayerStopFilled}
            primaryClassName="stroke-sky-600"
            secondaryClassName="fill-red-700 stroke-red-700"
          />
          {isTesting
            ? t("Project.Execution.Test.Stop")
            : t("Project.Execution.Test.Label")}
        </Button>
      )}
    </div>
  )
}

export default DeviceOutputTest
