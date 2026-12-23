import NumberField from "@/components/controllers/NumberField"
import PinField, { PinOptions } from "@/components/controllers/PinField"
import SelectField from "@/components/controllers/SelectField"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Switch } from "@/components/ui/switch"
import { STEPPER_NO_AUTO_ZERO_PIN } from "@/lib/controller"
import { BoardPin, FirmwareDevice } from "@/types/controller"
import { IconArrowsExchange } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

type StepperDevice = Extract<FirmwareDevice, { Type: "Stepper" }>

/** A driver only needs pins 1 and 2; the firmware expects them again as pins 3 and 4 */
const DRIVER_MODE = 2

/** The modes the firmware knows, in the order of the classic controller settings */
const MODES = [1, 0, DRIVER_MODE]

/** Only a custom stepper can change the mode and the backlash */
const CUSTOM_PROFILE = 255

/** The presets of the classic controller settings (MFStepperPanel.Profiles), in the same order */
const PROFILES = [
  {
    id: 1,
    Mode: 1,
    Backlash: 6,
    Speed: 1400,
    Acceleration: 2800,
    StepsPerRevolution: 4096,
  },
  {
    id: 0,
    Mode: 0,
    Backlash: 3,
    Speed: 467,
    Acceleration: 800,
    StepsPerRevolution: 2040,
  },
  {
    id: 2,
    Mode: 1,
    Backlash: 0,
    Speed: 1800,
    Acceleration: 3600,
    StepsPerRevolution: 1100,
  },
  {
    id: 3,
    Mode: DRIVER_MODE,
    Backlash: 0,
    Speed: 400,
    Acceleration: 800,
    StepsPerRevolution: 1000,
  },
  {
    id: CUSTOM_PROFILE,
    Speed: 400,
    Acceleration: 800,
    StepsPerRevolution: 1000,
  },
]

/** The board doesn't store these values. They are the defaults of an output config. */
const OUTPUT_DEFAULTS = ["Speed", "Acceleration", "StepsPerRevolution"] as const

/** The firmware stores the backlash as a signed byte */
const MAX_BACKLASH = 127

type StepperPanelProps = PinOptions & {
  device: StepperDevice
  onChange: (device: FirmwareDevice) => void
}

/** The settings of a stepper */
const StepperPanel = ({
  device,
  onChange,
  ...pinOptions
}: StepperPanelProps) => {
  const { t } = useTranslation("controller-management")
  const { pins, freePins, disabled } = pinOptions
  const isDriver = device.Mode === DRIVER_MODE
  const isCustom = device.Profile === CUSTOM_PROFILE
  const selectedProfile = PROFILES.find(({ id }) => id === device.Profile)

  // Without a driver, a stepper needs two more pins
  const canUseMode = (mode: number) =>
    mode === DRIVER_MODE || !isDriver || freePins.length >= 2

  const withMode = (stepper: StepperDevice, Mode: number): StepperDevice => {
    if (Mode === DRIVER_MODE)
      return { ...stepper, Mode, Pin3: stepper.Pin1, Pin4: stepper.Pin2 }
    if (!isDriver) return { ...stepper, Mode }
    const [pin3, pin4] = freePins
    return { ...stepper, Mode, Pin3: `${pin3.Pin}`, Pin4: `${pin4.Pin}` }
  }

  const changeProfile = (id: number) => {
    const profile = PROFILES.find((profile) => profile.id === id)
    const stepper = { ...device, Profile: id }
    if (profile?.Mode === undefined) return onChange(stepper)
    onChange(
      withMode(
        { ...stepper, Backlash: profile.Backlash, Deactivate: false },
        profile.Mode,
      ),
    )
  }

  // The driver repeats its pins as pins 3 and 4
  const changePin1 = (Pin1: string) =>
    onChange({ ...device, Pin1, Pin3: isDriver ? Pin1 : device.Pin3 })
  const changePin2 = (Pin2: string) =>
    onChange({ ...device, Pin2, Pin4: isDriver ? Pin2 : device.Pin4 })

  // The firmware stores pin 0 for no auto zero, so pin 0 can't be used for it
  const noAutoZero: BoardPin = {
    Pin: Number(STEPPER_NO_AUTO_ZERO_PIN),
    Name: t("ControllerManagement.DeviceConfiguration.Form.AutoZeroNone"),
    isAnalog: false,
    isPWM: false,
    isI2C: false,
  }

  return (
    <>
      <PinField
        id="device-pin-1"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinNumber", {
          number: 1,
        })}
        value={device.Pin1}
        onChange={changePin1}
        {...pinOptions}
      />
      <PinField
        id="device-pin-2"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinNumber", {
          number: 2,
        })}
        value={device.Pin2}
        onChange={changePin2}
        {...pinOptions}
      />
      {!isDriver && (
        <>
          <PinField
            id="device-pin-3"
            label={t(
              "ControllerManagement.DeviceConfiguration.Form.PinNumber",
              { number: 3 },
            )}
            value={device.Pin3}
            onChange={(Pin3) => onChange({ ...device, Pin3 })}
            {...pinOptions}
          />
          <PinField
            id="device-pin-4"
            label={t(
              "ControllerManagement.DeviceConfiguration.Form.PinNumber",
              { number: 4 },
            )}
            value={device.Pin4}
            onChange={(Pin4) => onChange({ ...device, Pin4 })}
            {...pinOptions}
          />
          <Button
            variant="outline"
            size="sm"
            className="h-8 self-start"
            disabled={disabled}
            onClick={() =>
              // the firmware runs through the steps backwards with these pins swapped
              onChange({
                ...device,
                Pin1: device.Pin2,
                Pin2: device.Pin1,
                Pin3: device.Pin4,
                Pin4: device.Pin3,
              })
            }
          >
            <IconArrowsExchange />
            {t("ControllerManagement.DeviceConfiguration.Form.SwapDirection")}
          </Button>
        </>
      )}
      <PinField
        id="device-pin-auto-zero"
        label={t("ControllerManagement.DeviceConfiguration.Form.PinAutoZero")}
        value={device.BtnPin}
        onChange={(BtnPin) => onChange({ ...device, BtnPin })}
        pins={[noAutoZero, ...pins.filter((pin) => pin.Pin !== noAutoZero.Pin)]}
        freePins={[noAutoZero, ...freePins]}
        disabled={disabled}
      />
      <SelectField
        id="device-stepper-profile"
        label={t("ControllerManagement.DeviceConfiguration.Form.Preset")}
        options={PROFILES.map(({ id, Mode }) => ({
          value: `${id}`,
          label: t(
            `ControllerManagement.DeviceConfiguration.Form.Presets.${id}`,
          ),
          disabled: Mode !== undefined && !canUseMode(Mode),
        }))}
        value={`${device.Profile}`}
        onChange={(id) => changeProfile(Number(id))}
        disabled={disabled}
      />
      <SelectField
        id="device-stepper-mode"
        label={t("ControllerManagement.DeviceConfiguration.Form.StepperMode")}
        options={MODES.map((mode) => ({
          value: `${mode}`,
          label: t(
            `ControllerManagement.DeviceConfiguration.Form.StepperModes.${mode}`,
          ),
          disabled: !canUseMode(mode),
        }))}
        value={`${device.Mode}`}
        onChange={(mode) => onChange(withMode(device, Number(mode)))}
        disabled={disabled || !isCustom}
      />
      <NumberField
        id="device-stepper-backlash"
        label={t("ControllerManagement.DeviceConfiguration.Form.Backlash")}
        value={device.Backlash}
        max={MAX_BACKLASH}
        onChange={(Backlash) => onChange({ ...device, Backlash })}
        disabled={disabled || !isCustom}
      />
      {selectedProfile &&
        OUTPUT_DEFAULTS.map((field) => (
          <div key={field} className="flex flex-col gap-2">
            <Label htmlFor={`device-stepper-${field}`}>
              {t(`ControllerManagement.DeviceConfiguration.Form.${field}`)}
            </Label>
            <Input
              id={`device-stepper-${field}`}
              className="w-72"
              value={selectedProfile[field]}
              disabled
            />
          </div>
        ))}
      <div className="flex flex-row items-center gap-2">
        <Switch
          id="device-stepper-deactivate"
          checked={device.Deactivate}
          onCheckedChange={(Deactivate) => onChange({ ...device, Deactivate })}
          disabled={disabled}
        />
        <Label htmlFor="device-stepper-deactivate">
          {t("ControllerManagement.DeviceConfiguration.Form.Deactivate")}
        </Label>
      </div>
    </>
  )
}

export default StepperPanel
