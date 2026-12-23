import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { CustomDeviceDefinition, FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

type CustomDevicePanelProps = PinOptions & {
  device: Extract<FirmwareDevice, { Type: "CustomDevice" }>
  definition: CustomDeviceDefinition
  onChange: (device: FirmwareDevice) => void
}

/** The settings of a custom device; its definition says which ones it has */
const CustomDevicePanel = ({
  device,
  definition,
  onChange,
  ...pinOptions
}: CustomDevicePanelProps) => {
  const { t } = useTranslation("controller-management")
  const { Pins, I2C, Custom } = definition.Config

  const changePin = (changedIndex: number, value: string) => {
    const ConfiguredPins = Pins.map((_, index) =>
      index === changedIndex ? value : (device.ConfiguredPins[index] ?? ""),
    )
    onChange({ ...device, ConfiguredPins })
  }

  return (
    <>
      {I2C?.Enabled ? (
        <SelectField
          id="device-custom-address"
          label={t("ControllerManagement.DeviceConfiguration.Form.Address")}
          options={I2C.Addresses.map((address) => ({
            value: `${Number(address)}`,
            label: address,
          }))}
          // the firmware stores the address in place of the pins
          value={device.ConfiguredPins[0]}
          onChange={(address) =>
            onChange({ ...device, ConfiguredPins: [address] })
          }
          disabled={pinOptions.disabled}
        />
      ) : (
        Pins.map((label, index) => (
          <PinField
            key={index}
            id={`device-pin-custom-${index}`}
            label={label}
            value={device.ConfiguredPins[index]}
            onChange={(value) => changePin(index, value)}
            {...pinOptions}
          />
        ))
      )}
      {Custom?.Enabled && (
        <div className="flex flex-col gap-2">
          <Label htmlFor="device-custom-config">
            {t(
              "ControllerManagement.DeviceConfiguration.Form.AdditionalSettings",
            )}
          </Label>
          <Input
            id="device-custom-config"
            value={device.Config}
            disabled={pinOptions.disabled}
            onChange={(e) => onChange({ ...device, Config: e.target.value })}
          />
        </div>
      )}
    </>
  )
}

export default CustomDevicePanel
