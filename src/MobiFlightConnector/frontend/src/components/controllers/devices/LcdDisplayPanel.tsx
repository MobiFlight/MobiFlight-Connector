import NumberField from "@/components/controllers/NumberField"
import SelectField from "@/components/controllers/SelectField"
import { formatI2CAddress } from "@/lib/controller"
import { FirmwareDevice } from "@/types/controller"
import { useTranslation } from "react-i18next"

/** The addresses of the usual I2C adapters: 0x20 to 0x27 and 0x38 to 0x3F */
const ADDRESSES = [
  0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x38, 0x39, 0x3a, 0x3b, 0x3c,
  0x3d, 0x3e, 0x3f,
]

/** The firmware stores columns and lines as a byte */
const MAX_SIZE = 255

type LcdDisplayPanelProps = {
  device: Extract<FirmwareDevice, { Type: "LcdDisplay" }>
  onChange: (device: FirmwareDevice) => void
  disabled: boolean
}

/** The settings of an LCD display; it is connected to the I2C pins of the board */
const LcdDisplayPanel = ({
  device,
  onChange,
  disabled,
}: LcdDisplayPanelProps) => {
  const { t } = useTranslation("controller-management")

  return (
    <>
      <SelectField
        id="device-lcd-address"
        label={t("ControllerManagement.DeviceConfiguration.Form.Address")}
        options={ADDRESSES.map((address) => ({
          value: `${address}`,
          label: formatI2CAddress(address),
        }))}
        value={`${device.Address}`}
        onChange={(address) =>
          onChange({ ...device, Address: Number(address) })
        }
        disabled={disabled}
      />
      <NumberField
        id="device-lcd-columns"
        label={t("ControllerManagement.DeviceConfiguration.Form.Columns")}
        value={device.Cols}
        max={MAX_SIZE}
        onChange={(Cols) => onChange({ ...device, Cols })}
        disabled={disabled}
      />
      <NumberField
        id="device-lcd-lines"
        label={t("ControllerManagement.DeviceConfiguration.Form.Lines")}
        value={device.Lines}
        max={MAX_SIZE}
        onChange={(Lines) => onChange({ ...device, Lines })}
        disabled={disabled}
      />
    </>
  )
}

export default LcdDisplayPanel
