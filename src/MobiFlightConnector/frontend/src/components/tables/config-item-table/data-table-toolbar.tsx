import {
  IconBan,
  IconFilter,
  IconSelectAll,
  IconToggleLeft,
  IconTrash,
  IconX,
} from "@tabler/icons-react"
import { Table } from "@tanstack/react-table"

import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
// import { DataTableViewOptions } from "@/app/examples/tasks/components/data-table-view-options"

import { DataTableFacetedFilter } from "./data-table-faceted-filter"
import { IConfigItem } from "@/types"
import { useTranslation } from "react-i18next"
import ToolTip from "@/components/ToolTip"
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"
import {
  Command,
  CommandItem,
  CommandList,
  CommandShortcut,
} from "@/components/ui/command"
import { DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { cn } from "@/lib/utils"
import { Controller } from "@/types/controller"
import { useControllerDefinitionsStore } from "@/stores/definitionStore"
import { getDeviceFilterLabel } from "./deviceFilterLabel"

interface DataTableToolbarProps<TData> {
  disabled?: boolean
  table: Table<TData>
  items: IConfigItem[]
  onDeleteSelected: () => void
  onToggleSelected: () => void
  onClearSelected: () => void
}

export function DataTableToolbar<TData>({
  disabled = false,
  table,
  items,
  onDeleteSelected,
  onToggleSelected,
  onClearSelected,
}: DataTableToolbarProps<TData>) {
  // TODO: Fix this to work with React Compiler, changes done to table columns does not trigger a re-render
  "use no memo"

  const { t } = useTranslation()
  const JoystickDefinitions = useControllerDefinitionsStore(
    (state) => state.JoystickDefinitions,
  )
  const MidiControllerDefinitions = useControllerDefinitionsStore(
    (state) => state.MidiControllerDefinitions,
  )

  const isFiltered = table.getState().columnFilters.length > 0
  const isRowsSelected = table.getSelectedRowModel().rows.length > 0

  const configTypes = [...new Set(items.map((item) => item.Type))].map(
    (type) => {
      const value = type
      const label = t(`Types.${type}`)
      return {
        label: label,
        value: value,
      }
    },
  )

  const uniqueControllers: Record<string, Partial<Controller>> = {}
  items.forEach((item) => {
    const controller = item.Controller
    if (controller) {
      const key = `${controller.Name}:${controller.Serial}`
      uniqueControllers[key] = controller
    } else {
      uniqueControllers[":empty:"] = { Name: "", Serial: "" }
    }
  })

  const controller = Object.values(uniqueControllers)
    .map((controller) => {
      const label = controller.Name
      const labelIsSet = label != null && label != "" && label != "-"
      return {
        label: labelIsSet ? label : t(`ConfigList.Toolbar.NotSet`),
        value: `${controller.Name}:${controller.Serial}`,
        icon: labelIsSet ? undefined : IconBan,
      }
    })
    .sort((a) => (a.label === t(`ConfigList.Toolbar.NotSet`) ? 1 : -1))

  const deviceTypes = [
    // these are output devices
    ...new Set(
      items
        .filter((item) => item.Type == "OutputConfigItem")
        .map((item) => item.Device?.Type ?? "-"),
    ),
    // these are input devices
    ...new Set(
      items
        .filter((item) => item.Type == "InputConfigItem")
        .map((item) => item.Device?.Type ?? "-"),
    ),
  ]
    .map((type) => {
      const label =
        type != "-" ? t(`Types.${type}`) : t(`ConfigList.Toolbar.NotSet`)
      const labelIsSet = label != "-"
      return {
        label: label,
        value: type,
        icon: labelIsSet ? undefined : IconBan,
      }
    })
    .sort((a) => (a.label === t(`ConfigList.Toolbar.NotSet`) ? 1 : -1))

  // Use the controller definition labels, e.g. "COM1 inner CW" instead of "Button 24"
  const deviceLabel = (item: IConfigItem) =>
    getDeviceFilterLabel(item, JoystickDefinitions, MidiControllerDefinitions)

  // One set across outputs and inputs: an input and an output can share a label
  // (e.g. the "AP" button and the "AP" LED of the Logitech Multi Panel).
  const deviceNames = [
    ...new Set([
      // these are output devices
      ...items
        .filter((item) => item.Type == "OutputConfigItem")
        .map(deviceLabel),
      // these are input devices
      ...items
        .filter((item) => item.Type == "InputConfigItem")
        .map(deviceLabel),
    ]),
  ]
    .map((device) => {
      const label = device
      return {
        label: label != "-" ? label : t(`ConfigList.Toolbar.NotSet`),
        value: label,
        icon: label == "-" ? IconBan : undefined,
      }
    })
    .sort((a) => (a.label === t(`ConfigList.Toolbar.NotSet`) ? 1 : -1))

  return (
    <div
      data-testid="filter-toolbar"
      className="flex items-center justify-between"
      // prevent the bubbling of keydown events
      // this is needed to prevent the table from handling the keydown events
      onKeyDown={(event) => {
        event.stopPropagation()
      }}
    >
      <div className="-ml-3 flex flex-1 items-center space-x-2 md:ml-0">
        <IconFilter
          className={cn(
            "hidden md:flex",
            !disabled ? "stroke-primary" : "stroke-secondary",
          )}
        />
        <Input
          disabled={disabled}
          placeholder={t("ConfigList.Toolbar.Search.Placeholder")}
          value={(table.getColumn("Name")?.getFilterValue() as string) ?? ""}
          onChange={(event) => {
            table.getColumn("Name")?.setFilterValue(event.target.value)
          }}
          className="h-8 w-[150px] lg:w-[250px]"
        />
        {table.getColumn("ConfigType") && (
          <DataTableFacetedFilter
            disabled={disabled}
            column={table.getColumn("ConfigType")}
            title={t("ConfigList.Toolbar.Filter.ConfigType")}
            options={configTypes}
          />
        )}
        {table.getColumn("Controller") && (
          <DataTableFacetedFilter
            disabled={disabled}
            column={table.getColumn("Controller")}
            title={t("ConfigList.Toolbar.Filter.Device")}
            options={controller}
          />
        )}
        {table.getColumn("Type") && (
          <DataTableFacetedFilter
            disabled={disabled}
            column={table.getColumn("Type")}
            title={t("ConfigList.Toolbar.Filter.Type")}
            options={deviceTypes}
          />
        )}
        {table.getColumn("Device") && (
          <DataTableFacetedFilter
            disabled={disabled}
            column={table.getColumn("Device")}
            title={t("ConfigList.Toolbar.Filter.Name")}
            options={deviceNames}
          />
        )}
        {isFiltered && (
          <ToolTip
            content={t("ConfigList.Toolbar.Reset")}
            className="z-1000 xl:hidden"
          >
            <Button
              variant="ghost"
              onClick={() => table.resetColumnFilters()}
              className="hidden h-8 px-2 lg:flex xl:px-3"
            >
              <span className="hidden xl:flex">
                {t("ConfigList.Toolbar.Reset")}
              </span>
              <IconX className="h-4 w-4 xl:ml-2" />
            </Button>
          </ToolTip>
        )}
        {isRowsSelected && (
          <div>
            <div className="">
              <Popover>
                <PopoverTrigger asChild>
                  <Button
                    disabled={disabled}
                    variant="ghost"
                    size="sm"
                    className={cn("h-8")}
                  >
                    <IconSelectAll />
                    {t("ConfigList.Toolbar.SelectedRows.Commands.Label", {
                      count: table.getSelectedRowModel().rows.length,
                    })}
                  </Button>
                </PopoverTrigger>
                <PopoverContent className="w-[200px] p-0" align="start">
                  <Command>
                    <CommandList>
                      <CommandItem
                        className="text-base"
                        onSelect={onDeleteSelected}
                      >
                        <IconTrash />
                        {t("ConfigList.Toolbar.SelectedRows.Commands.Delete")}
                        <CommandShortcut>
                          <span className="rounded-md border-2 border-solid px-2 text-xs">
                            del
                          </span>
                        </CommandShortcut>
                      </CommandItem>
                      <CommandItem
                        className="text-base"
                        onSelect={onToggleSelected}
                      >
                        <IconToggleLeft />
                        {t("ConfigList.Toolbar.SelectedRows.Commands.Toggle")}
                        <CommandShortcut>
                          <span className="rounded-md border-2 border-solid px-2 text-xs">
                            space
                          </span>
                        </CommandShortcut>
                      </CommandItem>
                      <DropdownMenuSeparator />
                      <CommandItem
                        className="text-base"
                        onSelect={onClearSelected}
                      >
                        <IconX />
                        {t("ConfigList.Toolbar.SelectedRows.Commands.Clear")}
                        <CommandShortcut>
                          <span className="rounded-md border-2 border-solid px-2 text-xs">
                            esc
                          </span>
                        </CommandShortcut>
                      </CommandItem>
                    </CommandList>
                  </Command>
                </PopoverContent>
              </Popover>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
