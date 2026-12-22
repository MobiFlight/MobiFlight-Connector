import ComboBox from "@/components/ComboBox"
import DeviceIcon from "@/components/icons/DeviceIcon"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import {
  getFreePins,
  getNameProblem,
  MAX_DEVICE_NAME_LENGTH,
  RESERVED_NAME_CHARACTERS,
} from "@/lib/deviceConfiguration"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { BoardPin, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { IconTrash } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

type DeviceFormProps = {
  device: FirmwareDevice
  /** All devices of the controller, for the pins they use */
  devices: FirmwareDevice[]
  /** The pins of the board */
  pins: BoardPin[]
  /** Why the settings can't be changed; undefined if they can */
  readOnlyReason?: string
  /** Whether a problem with the name is shown, after the user tried to apply the changes */
  showNameProblem: boolean
  onChange: (device: FirmwareDevice) => void
  onRemove: () => void
}

/** Edits the settings of a device: first the name, then the pins, then the other options */
const DeviceForm = ({
  device,
  devices,
  pins,
  readOnlyReason,
  showNameProblem,
  onChange,
  onRemove,
}: DeviceFormProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-form")

  const nameProblem = showNameProblem
    ? getNameProblem(device, devices)
    : undefined
  const otherDevices = devices.filter((other) => other !== device)
  const freePins = getFreePins(pins, otherDevices)

  return (
    <section
      aria-label={device.Name}
      title={readOnlyReason}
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
        <Button
          variant="outline"
          size="sm"
          className="ml-auto h-8"
          disabled={!!readOnlyReason}
          onClick={onRemove}
        >
          <IconTrash />
          {t("Dialog.General.Remove")}
        </Button>
      </div>
      <div className="flex flex-col gap-2">
        <Label htmlFor="device-name">
          {t("ControllerManagement.DeviceConfiguration.Form.Name")}
        </Label>
        <Input
          id="device-name"
          value={device.Name}
          className={nameProblem ? "border-red-500" : ""}
          aria-invalid={!!nameProblem}
          aria-describedby={nameProblem ? "device-name-error" : undefined}
          disabled={!!readOnlyReason}
          onChange={(e) => onChange({ ...device, Name: e.target.value })}
        />
        {nameProblem && (
          <p id="device-name-error" className="text-sm text-red-500">
            {t(
              `ControllerManagement.DeviceConfiguration.Form.NameError.${nameProblem}`,
              {
                max: MAX_DEVICE_NAME_LENGTH,
                characters: RESERVED_NAME_CHARACTERS.join(" "),
              },
            )}
          </p>
        )}
      </div>
      {(device.Type === "Button" || device.Type === "Output") && (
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
            // selecting the current pin again would clear it
            setSelected={(pin) =>
              pin && onChange({ ...device, Pin: `${pin.Pin}` })
            }
            disabled={!!readOnlyReason}
            isItemDisabled={(pin) => !freePins.includes(pin)}
            align="start"
          />
        </div>
      )}
    </section>
  )
}

export default DeviceForm
