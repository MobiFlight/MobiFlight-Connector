import PinField, { PinOptions } from "@/components/controllers/PinField"
import { Label } from "@/components/ui/label"
import { Slider } from "@/components/ui/slider"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

type AnalogInputPanelProps = PinOptions & {
  device: Extract<FirmwareDevice, { Type: "AnalogInput" }>
  onChange: (device: FirmwareDevice) => void
}

/** The settings of an analog input */
const AnalogInputPanel = ({
  device,
  onChange,
  ...pinOptions
}: AnalogInputPanelProps) => {
  const { t } = useTranslation("controller-management")

  return (
    <>
      <PinField
        id="device-pin"
        label={t("ControllerManagement.DeviceConfiguration.Form.Pin")}
        value={device.Pin}
        onChange={(Pin) => onChange({ ...device, Pin })}
        {...pinOptions}
      />
      <div
        role="group"
        aria-labelledby="device-sensitivity-label"
        className="flex w-72 flex-col gap-2"
      >
        <Label id="device-sensitivity-label">
          {t("ControllerManagement.DeviceConfiguration.Form.Sensitivity")} (
          {device.Sensitivity})
        </Label>
        {/* the firmware reports a change of at least this value, so 1 is the most sensitive */}
        <div className="text-muted-foreground flex flex-row justify-between text-xs">
          <span className="text-xs">
            {t("ControllerManagement.DeviceConfiguration.Form.SensitivityHigh")}
          </span>
          <span className="text-xs">
            {t("ControllerManagement.DeviceConfiguration.Form.SensitivityLow")}
          </span>
        </div>
        <Slider
          min={1}
          max={20}
          step={1}
          value={[Number(device.Sensitivity)]}
          onValueChange={([sensitivity]) =>
            onChange({ ...device, Sensitivity: `${sensitivity}` })
          }
          disabled={pinOptions.disabled}
        />
      </div>
    </>
  )
}

export default AnalogInputPanel
