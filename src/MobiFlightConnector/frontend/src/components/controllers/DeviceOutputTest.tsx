import TwoStateIcon from "@/components/icons/TwoStateIcon"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { toConnectorValue, toText } from "@/lib/connectorValue"
import { getShiftRegisterPins } from "@/lib/controller"
import { createDeviceTestItem, useDeviceTest } from "@/lib/hooks/useDeviceTest"
import { Controller, DeviceReference, FirmwareDevice } from "@/types/controller"
import { IconFlask, IconPlayerStopFilled } from "@tabler/icons-react"
import { useState } from "react"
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

type OutputTestFormProps = {
  controller: Controller
  output: DeviceReference
}

const OutputTestForm = ({ controller, output }: OutputTestFormProps) => {
  const { t } = useTranslation("controller-management")
  const { testedDevice, startTest, stopTest } = useDeviceTest(controller.Serial)
  const testItem = createTestItem(controller, output)
  const [value, setValue] = useState(() => toText(testItem.TestValue))
  const isTesting = testedDevice !== null

  const testValue = () =>
    startTest(output.Name, { ...testItem, TestValue: toConnectorValue(value) })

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
          onChange={(e) => setValue(e.target.value)}
          // a running test shows the new value once it is complete, not on every keystroke
          onBlur={() => isTesting && testValue()}
        />
      </div>
      <Button
        variant="outline"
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
    </div>
  )
}

type DeviceOutputTestProps = {
  controller: Controller
  device: FirmwareDevice
}

/** Shows an editable value on an uploaded output device */
const DeviceOutputTest = ({ controller, device }: DeviceOutputTestProps) => {
  const output = findOutput(controller, device)
  return output && <OutputTestForm controller={controller} output={output} />
}

export default DeviceOutputTest
