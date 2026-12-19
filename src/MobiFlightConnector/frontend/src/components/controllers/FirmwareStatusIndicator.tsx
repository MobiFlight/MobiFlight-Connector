import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import { getFirmwareAction } from "@/lib/controller"
import { Controller } from "@/types/controller"
import { useTranslation } from "react-i18next"

type FirmwareStatusIndicatorProps = {
  controller: Controller
}

/** Marks a controller whose firmware can be updated or installed; the details explain what to do */
const FirmwareStatusIndicator = ({
  controller,
}: FirmwareStatusIndicatorProps) => {
  const { t } = useTranslation("controller-management")
  const action = getFirmwareAction(controller)
  if (!action) return null

  return (
    <>
      <FirmwareActionIcon
        action={action}
        className="text-primary size-5 shrink-0"
      />
      <span className="sr-only">
        {t(`ControllerManagement.FirmwareAction.${action}`)}
      </span>
    </>
  )
}

export default FirmwareStatusIndicator
