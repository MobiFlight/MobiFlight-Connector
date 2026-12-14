import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { IConfigItem } from "@/types/config"
import { IconDots, IconEdit } from "@tabler/icons-react"
import { Row } from "@tanstack/react-table"
import ConfigItemRowContextMenu from "@/components/ConfigItemRowContextMenu"
import { useTranslation } from "react-i18next"
import { useNavigate } from "react-router"

interface ConfigItemTableActionsCellProps {
  row: Row<IConfigItem>
}

function ConfigItemTableActionsCell({ row }: ConfigItemTableActionsCellProps) {
  const { t } = useTranslation()
  const item = row.original
  const navigate = useNavigate()

  return (
    <div className="flex justify-center">
      <Button
        variant="outline"
        className="h-8 w-8 rounded-r-none border-r-0 p-0"
        onClick={() => {
          navigate("/config/" + item.GUID)
          return
        }}
      >
        <span className="sr-only">{t("ConfigList.ContextMenu.Edit")}</span>
        <IconEdit />
      </Button>
      <div
        className="relative"
        onContextMenu={(e) => {
          e.preventDefault()
        }}
      >
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="outline" className="h-8 w-8 rounded-l-none p-0">
              <span className="sr-only">{t("General.Action.OpenMenu")}</span>
              <IconDots className="h-4 w-4" />
            </Button>
          </DropdownMenuTrigger>
          <ConfigItemRowContextMenu item={item} />
        </DropdownMenu>
      </div>
    </div>
  )
}

export default ConfigItemTableActionsCell
