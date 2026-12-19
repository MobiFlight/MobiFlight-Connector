import { FirmwareAction } from "@/lib/controller"
import { IconCircleArrowDown, IconCircleArrowUp } from "@tabler/icons-react"

type FirmwareActionIconProps = {
  action: FirmwareAction
  className?: string
}

/** The same icon wherever a firmware action is offered, e.g. the status indicator in the list and the button in the details */
const FirmwareActionIcon = ({ action, className }: FirmwareActionIconProps) => {
  const Icon = action === "Update" ? IconCircleArrowUp : IconCircleArrowDown
  return <Icon className={className} aria-hidden />
}

export default FirmwareActionIcon
