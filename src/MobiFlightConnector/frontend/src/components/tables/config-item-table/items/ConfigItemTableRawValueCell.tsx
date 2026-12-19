import StatusIcon from "@/components/icons/StatusIcon"
import ValueIcon from "@/components/icons/ValueIcon"
import ToolTip from "@/components/ToolTip"
import { Badge } from "@/components/ui/badge"
import { useConfigItemStateValue } from "@/stores/configItemStateStore"
import { IConfigItem } from "@/types"
import { IconBuildingBroadcastTower } from "@tabler/icons-react"
import { Row } from "@tanstack/react-table"
import { isEmpty } from "lodash-es"
import { useTranslation } from "react-i18next"

interface ConfigItemTableRawValueCellProps {
  row: Row<IConfigItem>
}

function ConfigItemTableRawValueCell({
  row,
}: ConfigItemTableRawValueCellProps) {
  const item = row.original as IConfigItem
  // access the runtime state efficiently
  const runtimeState = useConfigItemStateValue(item.GUID)

  const Status = runtimeState?.Status ?? item.Status
  const Source = Status && !isEmpty(Status["Source"])

  const { t } = useTranslation()
  const label = runtimeState?.RawValue ?? item.RawValue
  // buttons and encoders send their event, e.g. PRESS; analog inputs only their value
  const inputEventLabel = t(`InputEvent.${label}`, { defaultValue: label })

  return (
    <div className="text-md" data-testid="raw-value">
      {!isEmpty(label) && !Source ? (
        item.Type == "InputConfigItem" ? (
          <ToolTip content={inputEventLabel}>
            <div className="flex flex-row justify-center">
              <Badge variant="secondary" className="truncate">
                {inputEventLabel}
              </Badge>
            </div>
          </ToolTip>
        ) : (
          <ToolTip content={label}>
            <div className="truncate px-2 text-sm">{label}</div>
          </ToolTip>
        )
      ) : Source ? (
        <div className="flex flex-row justify-center">
          <StatusIcon
            status="Source"
            condition={Source}
            title={
              Source
                ? t(`ConfigList.Status.Source.${Status["Source"]}`)
                : "available"
            }
            IconComponent={IconBuildingBroadcastTower}
          />
        </div>
      ) : (
        <ValueIcon />
      )}
    </div>
  )
}

export default ConfigItemTableRawValueCell
