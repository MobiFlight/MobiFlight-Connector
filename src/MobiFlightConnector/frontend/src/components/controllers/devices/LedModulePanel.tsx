import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { Label } from "@/components/ui/label"
import { Slider } from "@/components/ui/slider"
import { LED_MODULE_MODEL_MAX72XX } from "@/lib/controller"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

/** The values the firmware knows, in the order of the classic controller settings */
const MODEL_TYPES = [LED_MODULE_MODEL_MAX72XX, "253", "254"]

/** How many modules can be connected in a row */
const MODULE_COUNTS = ["1", "2", "3", "4", "5", "6", "7", "8"]

type LedModulePanelProps = PinOptions & {
  device: Extract<FirmwareDevice, { Type: "LedModule" }>
  onChange: (device: FirmwareDevice) => void
}

/** The settings of a 7-segment display */
const LedModulePanel = ({
  device,
  onChange,
  ...pinOptions
}: LedModulePanelProps) => {
  const { t } = useTranslation("controller-management")
  const isMax72xx = device.ModelType === LED_MODULE_MODEL_MAX72XX
  const freePin = pinOptions.freePins[0]

  // A TM1637 has no CS pin and can't be connected in a row
  const changeModelType = (ModelType: string) => {
    if (ModelType !== LED_MODULE_MODEL_MAX72XX)
      onChange({ ...device, ModelType, ClsPin: "0", NumModules: "1" })
    else if (freePin)
      onChange({ ...device, ModelType, ClsPin: `${freePin.Pin}` })
  }

  return (
    <>
      <PinField
        id="device-pin-din"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinDin")}
        value={device.DinPin}
        onChange={(DinPin) => onChange({ ...device, DinPin })}
        {...pinOptions}
      />
      {isMax72xx && (
        <PinField
          id="device-pin-cs"
          label={t("ControllerManagement.DeviceConfiguration.Form.PinCs")}
          value={device.ClsPin}
          onChange={(ClsPin) => onChange({ ...device, ClsPin })}
          {...pinOptions}
        />
      )}
      <PinField
        id="device-pin-clk"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinClk")}
        value={device.ClkPin}
        onChange={(ClkPin) => onChange({ ...device, ClkPin })}
        {...pinOptions}
      />
      <SelectField
        id="device-model-type"
        label={t("ControllerManagement.DeviceConfiguration.Form.DisplayType")}
        options={MODEL_TYPES.map((type) => ({
          value: type,
          label: t(
            `ControllerManagement.DeviceConfiguration.Form.DisplayTypes.${type}`,
          ),
          // it needs a free pin for CS
          disabled: type === LED_MODULE_MODEL_MAX72XX && !isMax72xx && !freePin,
        }))}
        value={device.ModelType}
        onChange={changeModelType}
        disabled={pinOptions.disabled}
      />
      {isMax72xx && (
        <SelectField
          id="device-module-count"
          label={t("ControllerManagement.DeviceConfiguration.Form.ModuleCount")}
          options={MODULE_COUNTS.map((count) => ({
            value: count,
            label: count,
          }))}
          value={device.NumModules}
          onChange={(NumModules) => onChange({ ...device, NumModules })}
          disabled={pinOptions.disabled}
        />
      )}
      <div
        role="group"
        aria-labelledby="device-brightness-label"
        className="flex w-72 flex-col gap-2"
      >
        <Label id="device-brightness-label">
          {t("ControllerManagement.DeviceConfiguration.Form.Brightness")} (
          {device.Brightness})
        </Label>
        <Slider
          min={1}
          max={15}
          step={1}
          value={[device.Brightness]}
          onValueChange={([Brightness]) => onChange({ ...device, Brightness })}
          disabled={pinOptions.disabled}
        />
      </div>
    </>
  )
}

export default LedModulePanel
