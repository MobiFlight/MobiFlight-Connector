import {
  ContextMenuContent,
  ContextMenuItem,
  ContextMenuLabel,
  ContextMenuSeparator,
} from "@/components/ui/context-menu"
import {
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
} from "@/components/ui/dropdown-menu"
import messageExchange from "@/lib/messageExchange"
import { IConfigItem } from "@/types"
import {
  CommandConfigContextMenu,
  CommandConfigBulkAction,
} from "@/types/commands"
import {
  IconEdit,
  IconPencil,
  IconTrash,
  IconCopy,
  IconFlask,
} from "@tabler/icons-react"
import { useContext } from "react"
import { useTranslation } from "react-i18next"
import { useNavigate } from "react-router"
import { ConfigItemTableContext } from "./tables/config-item-table/ConfigItemTableContext"

// Shared items — no Radix Content wrapper, just the items themselves
function MenuItems({
  item,
  Item,
  Label,
  Separator,
}: {
  item: IConfigItem
  Item: typeof DropdownMenuItem | typeof ContextMenuItem
  Label: typeof DropdownMenuLabel | typeof ContextMenuLabel
  Separator: typeof DropdownMenuSeparator | typeof ContextMenuSeparator
}) {
  const { t } = useTranslation()
  const { publish } = messageExchange
  const navigate = useNavigate()
  const context = useContext(ConfigItemTableContext)
  return (
    <>
      <Label>{t("ConfigList.ContextMenu.Label")}</Label>
      <Item
        onClick={() => {
          navigate("/config/" + item.GUID)
            return
        }}
      >
        <div className="flex items-center gap-2 [&_svg]:size-4">
          <IconEdit />
          <span>{t("ConfigList.ContextMenu.Edit")}</span>
        </div>
      </Item>
      <Separator />
      {/*
          using setTimeout makes sure the context menu closes before starting the edit,
          otherwise the input won't receive focus sometimes
       */}
      <Item
        onClick={() => setTimeout(() => context?.startNameEdit(item.GUID), 0)}
      >
        <div className="flex items-center gap-2 [&_svg]:size-4">
          <IconPencil />
          <span>{t("ConfigList.ContextMenu.Rename")}</span>
        </div>
      </Item>
      <Item
        onClick={() =>
          publish({
            key: "CommandConfigBulkAction",
            payload: { action: "delete", items: [item] },
          } as CommandConfigBulkAction)
        }
      >
        <div className="flex items-center gap-2 [&_svg]:size-4">
          <IconTrash />
          <span>{t("ConfigList.ContextMenu.Delete")}</span>
        </div>
      </Item>
      <Item
        onClick={() =>
          context?.onDuplicate() ||
          publish({
            key: "CommandConfigContextMenu",
            payload: { action: "duplicate", item },
          } as CommandConfigContextMenu)
        }
      >
        <div className="flex items-center gap-2 [&_svg]:size-4">
          <IconCopy />
          <span>{t("ConfigList.ContextMenu.Duplicate")}</span>
        </div>
      </Item>
      <Separator />
      <Item
        onClick={() =>
          publish({
            key: "CommandConfigContextMenu",
            payload: { action: "test", item },
          } as CommandConfigContextMenu)
        }
      >
        <div className="flex items-center gap-2 [&_svg]:size-4">
          <IconFlask />
          <span>{t("ConfigList.ContextMenu.Test")}</span>
        </div>
      </Item>
    </>
  )
}

export interface ConfigItemRowContextMenuProps {
  item: IConfigItem
  variant?: "dropdown" | "context"
}

const ConfigItemRowContextMenu = ({
  item,
  variant = "dropdown",
}: ConfigItemRowContextMenuProps) => {
  if (variant === "context") {
    return (
      <ContextMenuContent data-testid="config-item-context-menu">
        <MenuItems
          item={item}
          Item={ContextMenuItem}
          Label={ContextMenuLabel}
          Separator={ContextMenuSeparator}
        />
      </ContextMenuContent>
    )
  }

  return (
    <DropdownMenuContent
      align="end"
      data-testid="config-item-context-menu"
      // Prevent setting focus
      onCloseAutoFocus={(e) => e.preventDefault()}
    >
      <MenuItems
        item={item}
        Item={DropdownMenuItem}
        Label={DropdownMenuLabel}
        Separator={DropdownMenuSeparator}
      />
    </DropdownMenuContent>
  )
}
export default ConfigItemRowContextMenu
