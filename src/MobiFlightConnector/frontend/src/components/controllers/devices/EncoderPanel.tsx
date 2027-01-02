import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { Button } from "@/components/ui/button"
import { FirmwareDevice } from "@/types/controller"
import { IconArrowsExchange } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

/** The values the firmware knows, in the order of the classic controller settings */
const ENCODER_TYPES = ["0", "1", "2", "3", "4"]

type EncoderPanelProps = PinOptions & {
  device: Extract<FirmwareDevice, { Type: "Encoder" }>
  onChange: (device: FirmwareDevice) => void
}

/** The settings of an encoder */
const EncoderPanel = ({
  device,
  onChange,
  ...pinOptions
}: EncoderPanelProps) => {
  const { t } = useTranslation("controller-management")

  return (
    <>
      <PinField
        id="device-pin-left"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinLeft")}
        value={device.PinLeft}
        onChange={(PinLeft) => onChange({ ...device, PinLeft })}
        {...pinOptions}
      />
      <PinField
        id="device-pin-right"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinRight")}
        value={device.PinRight}
        onChange={(PinRight) => onChange({ ...device, PinRight })}
        {...pinOptions}
      />
      <Button
        variant="outline"
        size="sm"
        className="h-8 self-start"
        disabled={pinOptions.disabled}
        onClick={() =>
          onChange({
            ...device,
            PinLeft: device.PinRight,
            PinRight: device.PinLeft,
          })
        }
      >
        <IconArrowsExchange />
        {t("ControllerManagement.DeviceConfiguration.Form.SwapDirection")}
      </Button>
      <SelectField
        id="device-encoder-type"
        label={t("ControllerManagement.DeviceConfiguration.Form.EncoderType")}
        options={ENCODER_TYPES.map((type) => ({
          value: type,
          label: t(
            `ControllerManagement.DeviceConfiguration.Form.EncoderTypes.${type}`,
          ),
        }))}
        value={device.EncoderType}
        onChange={(EncoderType) => onChange({ ...device, EncoderType })}
        disabled={pinOptions.disabled}
      />
    </>
  )
}

export default EncoderPanel
