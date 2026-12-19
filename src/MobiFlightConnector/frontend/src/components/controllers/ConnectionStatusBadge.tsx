import { Badge } from "@/components/ui/badge"
import { getConnectionStatus } from "@/lib/controller"
import { Controller } from "@/types/controller"
import { IconAlertTriangle } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

type ConnectionStatusBadgeProps = {
  controller: Controller
}

const ConnectionStatusBadge = ({ controller }: ConnectionStatusBadgeProps) => {
  const { t } = useTranslation("controller-management")
  const connectionStatus = getConnectionStatus(controller)
  // The port is there but MobiFlight can't talk to the controller
  const hasWarning =
    connectionStatus === "Busy" || connectionStatus === "NotResponding"

  return (
    <Badge variant="secondary" className="gap-1">
      {hasWarning && (
        <IconAlertTriangle className="size-3.5 text-amber-500" aria-hidden />
      )}
      {t(`ControllerManagement.Status.${connectionStatus}`)}
    </Badge>
  )
}

export default ConnectionStatusBadge
