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
  AddDeviceProblem,
  AvailableDeviceType,
  getAddCustomDeviceProblem,
  getAddDeviceProblem,
  getCustomDeviceLimit,
  getDeviceLimit,
} from "@/lib/deviceConfiguration"
import {
  Controller,
  CustomDeviceDefinition,
  FirmwareDevice,
} from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { useTranslation } from "react-i18next"

/** The device types in the order of the drawer, the common ones first */
const DEVICE_TYPES: Record<"Inputs" | "Outputs", AvailableDeviceType[]> = {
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

/** A device type, or a custom device, that can be added with a click */
type AddableItem = {
  key: string
  type: DeviceElementType
  label: string
  description: string
  /** Why it can't be added; undefined if it can */
  problem?: string
  onAdd: () => void
}

type AddDeviceDrawerProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  controller: Controller | undefined
  /** The devices the controller has, including the ones that aren't uploaded yet */
  devices: FirmwareDevice[]
  onAdd: (type: AvailableDeviceType) => void
  onAddCustomDevice: (definition: CustomDeviceDefinition) => void
}

/** Lists the device types; a click on a type is enough, there is nothing to confirm */
const AddDeviceDrawer = ({
  open,
  onOpenChange,
  controller,
  devices,
  onAdd,
  onAddCustomDevice,
}: AddDeviceDrawerProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("add-device-drawer")

  const getProblemText = (
    problem: AddDeviceProblem | undefined,
    limit: number,
  ) =>
    problem &&
    t(`ControllerManagement.DeviceConfiguration.Add.${problem}`, { limit })

  const createItem = (type: AvailableDeviceType): AddableItem => ({
    key: type,
    type,
    label: t(`Types.${type}`),
    description: t(
      `ControllerManagement.DeviceConfiguration.Add.Types.${type}`,
    ),
    problem: getProblemText(
      getAddDeviceProblem(type, controller, devices),
      getDeviceLimit(type, controller),
    ),
    onAdd: () => onAdd(type),
  })

  const createCustomItem = (
    definition: CustomDeviceDefinition,
  ): AddableItem => ({
    key: definition.Info.Type,
    type: "CustomDevice",
    label: definition.Info.Label,
    description: definition.Info.Author,
    problem: getProblemText(
      getAddCustomDeviceProblem(definition, controller, devices),
      getCustomDeviceLimit(controller),
    ),
    onAdd: () => onAddCustomDevice(definition),
  })

  const groups = [
    { name: "Inputs", items: DEVICE_TYPES.Inputs.map(createItem) },
    { name: "Outputs", items: DEVICE_TYPES.Outputs.map(createItem) },
    {
      name: "CustomDevices",
      items: (controller?.CustomDeviceDefinitions ?? []).map(createCustomItem),
    },
  ].filter(({ items }) => items.length > 0)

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
          {groups.map(({ name, items }) => {
            const groupLabel = t(
              `ControllerManagement.DeviceConfiguration.Add.${name}`,
            )
            return (
              <section
                key={name}
                aria-label={groupLabel}
                className="flex flex-col gap-2"
              >
                <h3 className="text-muted-foreground text-sm font-semibold">
                  {groupLabel}
                </h3>
                <div className="border-border divide-border flex flex-col divide-y overflow-hidden rounded-md border">
                  {items.map((item) => (
                    <button
                      key={item.key}
                      type="button"
                      disabled={!!item.problem}
                      className="hover:bg-accent focus-visible:bg-accent flex cursor-pointer flex-row items-center gap-3 px-3 py-2 text-left outline-hidden disabled:pointer-events-none disabled:opacity-50"
                      onClick={() => {
                        item.onAdd()
                        onOpenChange(false)
                      }}
                    >
                      <DeviceIcon
                        variant={item.type}
                        disabled={!!item.problem}
                        className="h-5 w-5 shrink-0"
                      />
                      <span className="flex flex-col">
                        <span className="font-medium">{item.label}</span>
                        <span className="text-muted-foreground text-xs">
                          {item.problem ?? item.description}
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
