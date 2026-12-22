import DeviceIcon from "@/components/icons/DeviceIcon"
import {
  Drawer,
  DrawerContent,
  DrawerDescription,
  DrawerHeader,
  DrawerTitle,
} from "@/components/ui/drawer"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import {
  AvailableDeviceType,
  getAddDeviceProblem,
  getDeviceLimit,
  isAvailableDeviceType,
} from "@/lib/deviceConfiguration"
import { Controller, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { useTranslation } from "react-i18next"

/** The device types in the order of the drawer, the common ones first */
const DEVICE_TYPES: Record<"Inputs" | "Outputs", FirmwareDevice["Type"][]> = {
  Inputs: [
    "Button",
    "Encoder",
    "AnalogInput",
    "InputMultiplexer",
    "InputShiftRegister",
  ],
  Outputs: [
    "Output",
    "LedModule",
    "LcdDisplay",
    "Servo",
    "Stepper",
    "ShiftRegister",
  ],
}

type AddDeviceDrawerProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  controller: Controller | undefined
  /** The devices the controller has, including the ones that aren't uploaded yet */
  devices: FirmwareDevice[]
  onAdd: (type: AvailableDeviceType) => void
}

/** Lists the device types; a click on a type is enough, there is nothing to confirm */
const AddDeviceDrawer = ({
  open,
  onOpenChange,
  controller,
  devices,
  onAdd,
}: AddDeviceDrawerProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("add-device-drawer")

  const addDevice = (type: FirmwareDevice["Type"]) => {
    if (!isAvailableDeviceType(type)) return
    onAdd(type)
    onOpenChange(false)
  }

  const getProblem = (type: FirmwareDevice["Type"]) => {
    if (!isAvailableDeviceType(type)) return undefined
    const problem = getAddDeviceProblem(type, controller, devices)
    return (
      problem &&
      t(`ControllerManagement.DeviceConfiguration.Add.${problem}`, {
        limit: getDeviceLimit(type, controller),
      })
    )
  }

  return (
    <Drawer direction="right" open={open} onOpenChange={onOpenChange}>
      <DrawerContent data-testid="add-device-drawer">
        <DrawerHeader>
          <DrawerTitle className="text-2xl">
            {t("ControllerManagement.DeviceConfiguration.AddDevice")}
          </DrawerTitle>
          <DrawerDescription>
            {t("ControllerManagement.DeviceConfiguration.Add.Description")}
          </DrawerDescription>
        </DrawerHeader>
        <div className="flex grow flex-col gap-6 overflow-y-auto px-4 pb-4">
          {(["Inputs", "Outputs"] as const).map((group) => {
            const groupLabel = t(
              `ControllerManagement.DeviceConfiguration.Add.${group}`,
            )
            return (
              <section
                key={group}
                aria-label={groupLabel}
                className="flex flex-col gap-2"
              >
                <h3 className="text-muted-foreground text-sm font-semibold">
                  {groupLabel}
                </h3>
                <div className="border-border divide-border flex flex-col divide-y overflow-hidden rounded-md border">
                  {DEVICE_TYPES[group].map((type) => {
                    const problem = getProblem(type)
                    const disabled = !isAvailableDeviceType(type) || !!problem
                    return (
                      <button
                        key={type}
                        type="button"
                        disabled={disabled}
                        className="hover:bg-accent focus-visible:bg-accent flex cursor-pointer flex-row items-center gap-3 px-3 py-2 text-left outline-hidden disabled:pointer-events-none disabled:opacity-50"
                        onClick={() => addDevice(type)}
                      >
                        <DeviceIcon
                          variant={type as DeviceElementType}
                          disabled={disabled}
                          className="h-5 w-5 shrink-0"
                        />
                        <span className="flex flex-col">
                          <span className="font-medium">
                            {t(`Types.${type}`)}
                          </span>
                          <span className="text-muted-foreground text-xs">
                            {problem ??
                              t(
                                `ControllerManagement.DeviceConfiguration.Add.Types.${type}`,
                              )}
                          </span>
                        </span>
                      </button>
                    )
                  })}
                </div>
              </section>
            )
          })}
        </div>
      </DrawerContent>
    </Drawer>
  )
}

export default AddDeviceDrawer
