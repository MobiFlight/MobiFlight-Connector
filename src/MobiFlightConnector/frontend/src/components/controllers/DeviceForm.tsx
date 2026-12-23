import AnalogInputPanel from "@/components/controllers/devices/AnalogInputPanel"
import CustomDevicePanel from "@/components/controllers/devices/CustomDevicePanel"
import EncoderPanel from "@/components/controllers/devices/EncoderPanel"
import InputMultiplexerPanel from "@/components/controllers/devices/InputMultiplexerPanel"
import LcdDisplayPanel from "@/components/controllers/devices/LcdDisplayPanel"
import LedModulePanel from "@/components/controllers/devices/LedModulePanel"
import ShiftRegisterPanel from "@/components/controllers/devices/ShiftRegisterPanel"
import StepperPanel from "@/components/controllers/devices/StepperPanel"
import PinField from "@/components/controllers/PinField"
import DeviceIcon from "@/components/icons/DeviceIcon"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  getFreePins,
  getNameProblem,
  getSupportedPins,
  MAX_DEVICE_NAME_LENGTH,
  RESERVED_NAME_CHARACTERS,
} from "@/lib/deviceConfiguration"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import {
  BoardPin,
  CustomDeviceDefinition,
  FirmwareDevice,
} from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { IconTrash, IconX } from "@tabler/icons-react"
import { ReactNode } from "react"
import { useTranslation } from "react-i18next"

type DeviceFormProps = {
  device: FirmwareDevice
  /** All devices of the controller, for the pins they use */
  devices: FirmwareDevice[]
  /** The pins of the board */
  pins: BoardPin[]
  /** The custom devices the firmware supports */
  definitions?: CustomDeviceDefinition[]
  /** Why the settings can't be changed; undefined if they can */
  readOnlyReason?: string
  /** Whether a problem with the name is shown, after the user tried to apply the changes */
  showNameProblem: boolean
  onChange: (device: FirmwareDevice) => void
  onRemove: () => void
  onClose: () => void
  /** Stays visible below the settings */
  children?: ReactNode
}

/** Edits the settings of a device: first the name, then the pins, then the other options */
const DeviceForm = ({
  device,
  devices,
  pins,
  definitions,
  readOnlyReason,
  showNameProblem,
  onChange,
  onRemove,
  onClose,
  children,
}: DeviceFormProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-form")

  const nameProblem = showNameProblem
    ? getNameProblem(device, devices)
    : undefined
  const pinOptions = {
    pins: getSupportedPins(device.Type, pins),
    freePins: getFreePins(pins, devices, definitions),
    disabled: !!readOnlyReason,
  }
  const definition =
    device.Type === "CustomDevice"
      ? definitions?.find(({ Info }) => Info.Type === device.CustomType)
      : undefined

  return (
    <Card
      role="region"
      aria-label={device.Name}
      title={readOnlyReason}
      className="flex grow flex-col overflow-hidden border-none shadow-none"
    >
      <CardHeader>
        <div className="flex flex-row items-center gap-3">
          <DeviceIcon
            variant={device.Type as DeviceElementType}
            className="h-6 w-6 shrink-0"
          />
          <CardTitle>
            <h2>{t(`Types.${device.Type}`, { defaultValue: device.Type })}</h2>
          </CardTitle>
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
          <Button variant="ghost" size="icon" onClick={onClose}>
            <IconX />
            <span className="sr-only">{t("General.Close")}</span>
          </Button>
        </div>
      </CardHeader>
      <CardContent className="flex min-h-0 grow flex-col">
        {/* 4px extra on both sides, so the focus ring of a field is not cut off */}
        <ScrollArea className="-mx-1 min-h-0 grow">
          <div className="flex flex-col gap-6 pt-1 pr-4 pb-1 pl-1">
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
              <PinField
                id="device-pin"
                label={t("ControllerManagement.DeviceConfiguration.Form.Pin")}
                value={device.Pin}
                onChange={(Pin) => onChange({ ...device, Pin })}
                {...pinOptions}
              />
            )}
            {device.Type === "Servo" && (
              <PinField
                id="device-pin"
                label={t("ControllerManagement.DeviceConfiguration.Form.Pin")}
                value={device.DataPin}
                onChange={(DataPin) => onChange({ ...device, DataPin })}
                {...pinOptions}
              />
            )}
            {device.Type === "Encoder" && (
              <EncoderPanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "AnalogInput" && (
              <AnalogInputPanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {(device.Type === "ShiftRegister" ||
              device.Type === "InputShiftRegister") && (
              <ShiftRegisterPanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "LedModule" && (
              <LedModulePanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "Stepper" && (
              <StepperPanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "InputMultiplexer" && (
              <InputMultiplexerPanel
                device={device}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "CustomDevice" && definition && (
              <CustomDevicePanel
                device={device}
                definition={definition}
                onChange={onChange}
                {...pinOptions}
              />
            )}
            {device.Type === "LcdDisplay" && (
              <LcdDisplayPanel
                device={device}
                onChange={onChange}
                disabled={pinOptions.disabled}
              />
            )}
          </div>
        </ScrollArea>
        {children}
      </CardContent>
    </Card>
  )
}

export default DeviceForm
