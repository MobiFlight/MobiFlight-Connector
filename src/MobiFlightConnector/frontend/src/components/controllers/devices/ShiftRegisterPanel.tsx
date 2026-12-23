import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

/** How many 8-bit registers can be connected in a row */
const MODULE_COUNTS = ["1", "2", "3", "4"]

type ShiftRegisterPanelProps = PinOptions & {
  device: Extract<
    FirmwareDevice,
    { Type: "ShiftRegister" | "InputShiftRegister" }
  >
  onChange: (device: FirmwareDevice) => void
}

/** The settings of an output or input shift register */
const ShiftRegisterPanel = ({
  device,
  onChange,
  ...pinOptions
}: ShiftRegisterPanelProps) => {
  const { t } = useTranslation("controller-management")

  return (
    <>
      <PinField
        id="device-pin-latch"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinLatch")}
        value={device.LatchPin}
        onChange={(LatchPin) => onChange({ ...device, LatchPin })}
        {...pinOptions}
      />
      <PinField
        id="device-pin-clock"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinClock")}
        value={device.ClockPin}
        onChange={(ClockPin) => onChange({ ...device, ClockPin })}
        {...pinOptions}
      />
      <PinField
        id="device-pin-data"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinData")}
        value={device.DataPin}
        onChange={(DataPin) => onChange({ ...device, DataPin })}
        {...pinOptions}
      />
      <SelectField
        id="device-register-count"
        label={t("ControllerManagement.DeviceConfiguration.Form.RegisterCount")}
        options={MODULE_COUNTS.map((count) => ({ value: count, label: count }))}
        value={device.NumModules}
        onChange={(NumModules) => onChange({ ...device, NumModules })}
        disabled={pinOptions.disabled}
      />
    </>
  )
}

export default ShiftRegisterPanel
