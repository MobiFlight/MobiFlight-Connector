import DeviceIcon from "@/components/icons/DeviceIcon"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  formatI2CAddress,
  getDevicePins,
  getI2CAddress,
} from "@/lib/controller"
import { CustomDeviceDefinition, FirmwareDevice } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { useTranslation } from "react-i18next"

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

type DeviceListProps = {
  devices: FirmwareDevice[]
  /** The custom devices the firmware supports */
  definitions?: CustomDeviceDefinition[]
  filterText: string
  selectedIndex: number | undefined
  onSelect: (index: number) => void
}

/** The devices of the device configuration that match the filter */
const DeviceList = ({
  devices,
  definitions,
  filterText,
  selectedIndex,
  onSelect,
}: DeviceListProps) => {
  const { t } = useTranslation("controller-management")

  const filteredDevices = devices
    .map((device, index) => ({ device, index }))
    .filter(({ device }) => matchesFilter(device, definitions, filterText))
  const getConnection = (device: FirmwareDevice) => {
    const address = getI2CAddress(device, definitions)
    return address !== undefined
      ? formatI2CAddress(address)
      : getDevicePins(device, definitions).join(" · ")
  }
  const listLabel = t("ControllerManagement.Details.Devices")

  return filteredDevices.length === 0 ? (
    <p className="text-muted-foreground min-w-0 flex-1">
      {t("ControllerManagement.DeviceConfiguration.NoMatch")}
    </p>
  ) : (
    <ScrollArea className="h-full min-w-0 flex-1">
      <ul
        aria-label={listLabel}
        className="border-border divide-border flex flex-col divide-y overflow-hidden rounded-md border"
      >
        {filteredDevices.map(({ device, index }) => (
          <li
            key={index}
            aria-current={index === selectedIndex ? "true" : undefined}
            className="hover:bg-muted/40 aria-current:bg-primary/10"
          >
            <button
              type="button"
              className="focus-visible:bg-muted flex w-full cursor-pointer flex-row items-center gap-3 px-3 py-2 text-left outline-hidden"
              onClick={() => onSelect(index)}
            >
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
        ))}
      </ul>
    </ScrollArea>
  )
}

export default DeviceList
