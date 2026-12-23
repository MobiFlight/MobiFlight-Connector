import ComboBox from "@/components/ComboBox"
import PinField from "@/components/controllers/PinField"
import DeviceIcon from "@/components/icons/DeviceIcon"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Slider } from "@/components/ui/slider"
import {
  getFreePins,
  getNameProblem,
  getSupportedPins,
  MAX_DEVICE_NAME_LENGTH,
  RESERVED_NAME_CHARACTERS,
} from "@/lib/deviceConfiguration"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { BoardPin, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { IconArrowsExchange, IconTrash } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

/** The values the firmware knows, in the order of the classic controller settings */
const ENCODER_TYPES = ["0", "1", "2", "3", "4"]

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
  const pinFieldProps = {
    pins: getSupportedPins(device.Type, pins),
    freePins: getFreePins(pins, devices),
    disabled: !!readOnlyReason,
  }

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
      {(device.Type === "Button" ||
        device.Type === "Output" ||
        device.Type === "AnalogInput") && (
        <PinField
          id="device-pin"
          label={t("ControllerManagement.DeviceConfiguration.Form.Pin")}
          value={device.Pin}
          onChange={(Pin) => onChange({ ...device, Pin })}
          {...pinFieldProps}
        />
      )}
      {device.Type === "AnalogInput" && (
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
              {t(
                "ControllerManagement.DeviceConfiguration.Form.SensitivityHigh",
              )}
            </span>
            <span className="text-xs">
              {t(
                "ControllerManagement.DeviceConfiguration.Form.SensitivityLow",
              )}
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
            disabled={!!readOnlyReason}
          />
        </div>
      )}
      {device.Type === "Encoder" && (
        <>
          <PinField
            id="device-pin-left"
            label={t("ControllerManagement.DeviceConfiguration.Form.PinLeft")}
            value={device.PinLeft}
            onChange={(PinLeft) => onChange({ ...device, PinLeft })}
            {...pinFieldProps}
          />
          <PinField
            id="device-pin-right"
            label={t("ControllerManagement.DeviceConfiguration.Form.PinRight")}
            value={device.PinRight}
            onChange={(PinRight) => onChange({ ...device, PinRight })}
            {...pinFieldProps}
          />
          <Button
            variant="outline"
            size="sm"
            className="h-8 self-start"
            disabled={!!readOnlyReason}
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
          <div className="flex flex-col gap-2">
            <Label htmlFor="device-encoder-type">
              {t("ControllerManagement.DeviceConfiguration.Form.EncoderType")}
            </Label>
            <ComboBox
              id="device-encoder-type"
              variant="nofilter"
              widthClass="w-72"
              items={ENCODER_TYPES}
              selected={device.EncoderType}
              getValue={(type) => type}
              getLabel={(type) =>
                t(
                  `ControllerManagement.DeviceConfiguration.Form.EncoderTypes.${type}`,
                )
              }
              isSelected={(type, selected) => type === selected}
              // selecting the current type again would clear it
              setSelected={(EncoderType) =>
                EncoderType && onChange({ ...device, EncoderType })
              }
              disabled={!!readOnlyReason}
              align="start"
            />
          </div>
        </>
      )}
    </section>
  )
}

export default DeviceForm
