import DeviceIcon from "@/components/icons/DeviceIcon"
import {
  Drawer,
  DrawerContent,
  DrawerDescription,
  DrawerHeader,
  DrawerTitle,
} from "@/components/ui/drawer"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { FirmwareDevice } from "@/types/controller"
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
}

/** Lists the device types; a click on a type is enough, there is nothing to confirm */
const AddDeviceDrawer = ({ open, onOpenChange }: AddDeviceDrawerProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("add-device-drawer")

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
                  {DEVICE_TYPES[group].map((type) => (
                    <button
                      key={type}
                      type="button"
                      className="hover:bg-accent focus-visible:bg-accent flex cursor-pointer flex-row items-center gap-3 px-3 py-2 text-left outline-hidden"
                      onClick={() => onOpenChange(false)}
                    >
                      <DeviceIcon
                        variant={type as DeviceElementType}
                        className="h-5 w-5 shrink-0"
                      />
                      <span className="flex flex-col">
                        <span className="font-medium">
                          {t(`Types.${type}`)}
                        </span>
                        <span className="text-muted-foreground text-xs">
                          {t(
                            `ControllerManagement.DeviceConfiguration.Add.Types.${type}`,
                          )}
                        </span>
                      </span>
                    </button>
                  ))}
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
