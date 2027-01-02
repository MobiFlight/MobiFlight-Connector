import DragHandle from "@/components/DragHandle"
import { Switch } from "@/components/ui/switch"
import messageExchange from "@/lib/messageExchange"
import { CommandConfigBulkAction } from "@/types/commands"
import { IConfigItem } from "@/types/config"

import { Row } from "@tanstack/react-table"

interface ConfigItemTableActiveCellProps {
  row: Row<IConfigItem>
}

function ConfigItemTableActiveCell({ row }: ConfigItemTableActiveCellProps) {
  const { publish } = messageExchange
  const item = row.original as IConfigItem

  const handleToggle = (checked: boolean) => {
    if (checked === item.Active) return

    publish({
      key: "CommandConfigBulkAction",
      payload: {
        action: "toggle",
        items: [item],
      },
    } as CommandConfigBulkAction)
  }

  return (
    <div className="flex flex-row py-2">
      <DragHandle />
      <div className="flex flex-row items-center">
        <Switch
          checked={row.getValue("Active") as boolean}
          onCheckedChange={handleToggle}
          onClick={(event) => {
            event.stopPropagation()
          }}
        />
      </div>
    </div>
  )
}

export default ConfigItemTableActiveCell
