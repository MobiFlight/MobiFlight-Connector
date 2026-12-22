import ComboBox from "@/components/ComboBox"
import DeviceIcon from "@/components/icons/DeviceIcon"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { getFreePins } from "@/lib/deviceConfiguration"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { BoardPin, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { useTranslation } from "react-i18next"

type DeviceFormProps = {
  device: FirmwareDevice
  /** All devices of the controller, for the pins they use */
  devices: FirmwareDevice[]
  /** The pins of the board */
  pins: BoardPin[]
}

/** Shows the settings of a device */
const DeviceForm = ({ device, devices, pins }: DeviceFormProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-form")

  const hasSinglePin = device.Type === "Button" || device.Type === "Output"
  const otherDevices = devices.filter((other) => other !== device)
  const freePins = getFreePins(pins, otherDevices)

  return (
    <section
      aria-label={device.Name}
      className="border-border flex flex-col gap-6 rounded-md border p-4"
    >
      <div className="flex flex-row items-center gap-3">
        <DeviceIcon
          variant={device.Type as DeviceElementType}
          className="h-6 w-6 shrink-0"
        />
        <h3 className="text-lg font-semibold">
          {t(`Types.${device.Type}`, { defaultValue: device.Type })}
        </h3>
      </div>
      <div className="flex flex-col gap-2">
        <Label htmlFor="device-name">
          {t("ControllerManagement.DeviceConfiguration.Form.Name")}
        </Label>
        <Input id="device-name" value={device.Name} readOnly />
      </div>
      {hasSinglePin && (
        <div className="flex flex-col gap-2">
          <Label htmlFor="device-pin">
            {t("ControllerManagement.DeviceConfiguration.Form.Pin")}
          </Label>
          <ComboBox
            id="device-pin"
            items={pins}
            selected={pins.find((pin) => `${pin.Pin}` === device.Pin)}
            getValue={(pin) => `${pin.Pin}`}
            getLabel={(pin) => pin.Name}
            isSelected={(pin, selected) => pin.Pin === selected?.Pin}
            setSelected={() => {}}
            isItemDisabled={(pin) => !freePins.includes(pin)}
            align="start"
          />
        </div>
      )}
    </section>
  )
}

export default DeviceForm
