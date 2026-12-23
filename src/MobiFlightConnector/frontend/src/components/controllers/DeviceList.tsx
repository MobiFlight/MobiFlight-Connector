import DragHandle from "@/components/DragHandle"
import DeviceIcon from "@/components/icons/DeviceIcon"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  formatI2CAddress,
  getDevicePins,
  getI2CAddress,
} from "@/lib/controller"
import { CustomPointerSensor } from "@/lib/dnd-kit/CustomPointerSensor"
import { cn } from "@/lib/utils"
import { CustomDeviceDefinition, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { RestrictToVerticalAxis } from "@dnd-kit/abstract/modifiers"
import { RestrictToElement } from "@dnd-kit/dom/modifiers"
import { DragDropProvider, KeyboardSensor } from "@dnd-kit/react"
import { isSortable, useSortable } from "@dnd-kit/react/sortable"
import { useRef } from "react"
import { useTranslation } from "react-i18next"

/** A click and Enter select a device, so only moving the pointer or Space starts a drag */
const SENSORS = [
  CustomPointerSensor,
  KeyboardSensor.configure({
    keyboardCodes: {
      ...KeyboardSensor.defaults.keyboardCodes,
      start: ["Space"],
    },
  }),
]

/** Matches part of the name, or one of the pins exactly, so "2" doesn't find pin 22 */
const matchesFilter = (
  device: FirmwareDevice,
  definitions: CustomDeviceDefinition[] | undefined,
  filterText: string,
) => {
  const text = filterText.trim().toLowerCase()
  return (
    text === "" ||
    device.Name.toLowerCase().includes(text) ||
    getDevicePins(device, definitions).includes(text)
  )
}

type SortableDeviceListItemProps = {
  /** Stays the same when the device moves */
  id: string
  device: FirmwareDevice
  index: number
  selectedIndex: number | undefined
  onSelect: (index: number) => void
  getConnection: (device: FirmwareDevice) => string
  container: React.RefObject<HTMLElement | null>
  isSortingDisabled: boolean
}

const SortableDeviceListItem = ({
  id,
  device,
  index,
  selectedIndex,
  onSelect,
  getConnection,
  container,
  isSortingDisabled,
}: SortableDeviceListItemProps) => {
  const { t } = useTranslation("controller-management")
  const { handleRef, ref } = useSortable({
    id,
    index,
    disabled: isSortingDisabled,
    modifiers: [
      RestrictToVerticalAxis,
      RestrictToElement.configure({ element: () => container.current }),
    ],
  })

  return (
    <li
      ref={ref}
      aria-current={index === selectedIndex ? "true" : undefined}
      className="group/row bg-background"
    >
      <button
        ref={handleRef}
        type="button"
        aria-current={index === selectedIndex ? "true" : undefined}
        className="focus-visible:bg-muted hover:bg-muted/40 aria-current:bg-primary/10 flex w-full cursor-pointer flex-row items-center gap-3 px-3 py-2 pl-0 text-left outline-hidden"
        onClick={() => onSelect(index)}
      >
        <span className={cn(isSortingDisabled && "invisible")}>
          <DragHandle />
        </span>
        <DeviceIcon
          variant={device.Type as DeviceElementType}
          className="h-5 w-5 shrink-0"
        />
        <span className="flex min-w-0 grow flex-col">
          <span className="truncate font-medium">{device.Name}</span>
          <span className="text-muted-foreground text-xs">
            {t(`Types.${device.Type}`, {
              defaultValue: device.Type,
            })}
          </span>
        </span>
        <span className="text-muted-foreground shrink-0 text-xs tabular-nums">
          {getConnection(device)}
        </span>
      </button>
    </li>
  )
}

type DeviceListProps = {
  devices: FirmwareDevice[]
  /** The custom devices the firmware supports */
  definitions?: CustomDeviceDefinition[]
  filterText: string
  selectedIndex: number | undefined
  onSelect: (index: number) => void
  onMove: (from: number, to: number) => void
  readOnly: boolean
}

/** The devices of the device configuration that match the filter */
const DeviceList = ({
  devices,
  definitions,
  filterText,
  selectedIndex,
  onSelect,
  onMove,
  readOnly,
}: DeviceListProps) => {
  const { t } = useTranslation("controller-management")

  const filteredDevices = devices
    .map((device, index) => ({ device, index }))
    .filter(({ device }) => matchesFilter(device, definitions, filterText))
  // Two devices can have the same name until the changes are applied
  const getId = ({ Name }: FirmwareDevice, index: number) =>
    devices.findIndex((device) => device.Name === Name) === index
      ? Name
      : `${Name}-${index}`
  const getConnection = (device: FirmwareDevice) => {
    const address = getI2CAddress(device, definitions)
    return address !== undefined
      ? formatI2CAddress(address)
      : getDevicePins(device, definitions).join(" · ")
  }
  const listLabel = t("ControllerManagement.Details.Devices")
  const container = useRef<HTMLUListElement>(null)

  return filteredDevices.length === 0 ? (
    <p className="text-muted-foreground min-w-0 flex-1">
      {t("ControllerManagement.DeviceConfiguration.NoMatch")}
    </p>
  ) : (
    <DragDropProvider
      sensors={SENSORS}
      onDragEnd={({ operation, canceled }) => {
        const { source } = operation
        if (canceled || !isSortable(source)) return
        onMove(source.initialIndex, source.index)
      }}
    >
      <ScrollArea className="h-full min-w-0 flex-1">
        <ul
          ref={container}
          aria-label={listLabel}
          className="border-border divide-border flex flex-col divide-y overflow-hidden rounded-md border"
        >
          {filteredDevices.map(({ device, index }) => (
            <SortableDeviceListItem
              key={getId(device, index)}
              id={getId(device, index)}
              device={device}
              index={index}
              selectedIndex={selectedIndex}
              onSelect={onSelect}
              getConnection={getConnection}
              container={container}
              // the positions in a filtered list aren't the real ones
              isSortingDisabled={readOnly || filterText.trim() !== ""}
            />
          ))}
        </ul>
      </ScrollArea>
    </DragDropProvider>
  )
}

export default DeviceList
