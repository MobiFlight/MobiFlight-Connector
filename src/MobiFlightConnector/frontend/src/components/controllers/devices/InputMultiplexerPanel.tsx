import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

/** An 8-bit multiplexer has one byte, a 16-bit multiplexer two */
const BYTE_COUNTS = ["1", "2"]

type InputMultiplexerPanelProps = PinOptions & {
  device: Extract<FirmwareDevice, { Type: "InputMultiplexer" }>
  onChange: (device: FirmwareDevice) => void
}

/** The settings of an input multiplexer */
const InputMultiplexerPanel = ({
  device,
  onChange,
  ...pinOptions
}: InputMultiplexerPanelProps) => {
  const { t } = useTranslation("controller-management")

  const changeSelectPin = (changedIndex: number, value: string) => {
    const PinSx = device.Selector.PinSx.map((pin, index) =>
      index === changedIndex ? value : pin,
    )
    onChange({ ...device, Selector: { ...device.Selector, PinSx } })
  }

  return (
    <>
      <PinField
        id="device-pin-data"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinData")}
        value={device.DataPin}
        onChange={(DataPin) => onChange({ ...device, DataPin })}
        {...pinOptions}
      />
      <div className="flex flex-col gap-2">
        <div className="flex flex-row flex-wrap gap-4">
          {device.Selector.PinSx.map((pin, index) => (
            <PinField
              key={index}
              id={`device-pin-select-${index}`}
              label={t(
                "ControllerManagement.DeviceConfiguration.Form.PinSelect",
                { number: index },
              )}
              value={pin}
              onChange={(value) => changeSelectPin(index, value)}
              {...pinOptions}
            />
          ))}
        </div>
        <p className="text-muted-foreground text-xs">
          {t("ControllerManagement.DeviceConfiguration.Form.PinSelectHint")}
        </p>
      </div>
      <SelectField
        id="device-multiplexer-type"
        label={t(
          "ControllerManagement.DeviceConfiguration.Form.MultiplexerType",
        )}
        options={BYTE_COUNTS.map((count) => ({
          value: count,
          label: t(
            `ControllerManagement.DeviceConfiguration.Form.MultiplexerTypes.${count}`,
          ),
        }))}
        value={device.NumBytes}
        onChange={(NumBytes) => onChange({ ...device, NumBytes })}
        disabled={pinOptions.disabled}
      />
    </>
  )
}

export default InputMultiplexerPanel
