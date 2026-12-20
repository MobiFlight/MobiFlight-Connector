import { FirmwareJobStep } from "@/types/controller"
import { IconCircleCheck } from "@tabler/icons-react"
import { cn } from "@/lib/utils"
import { useTranslation } from "react-i18next"

type FirmwareJobSucceededProps = {
  step: FirmwareJobStep
  className?: string
}

/** Shows for a moment in place of the progress that a firmware job succeeded */
const FirmwareJobSucceeded = ({
  step,
  className,
}: FirmwareJobSucceededProps) => {
  const { t } = useTranslation("controller-management")

  return (
    <span
      className={cn("flex flex-row items-center gap-2 text-sm", className)}
      role="status"
    >
      <IconCircleCheck className="size-5 stroke-green-600" aria-hidden />
      {t(`ControllerManagement.FirmwareJob.Steps.${step}.Succeeded`)}
    </span>
  )
}

export default FirmwareJobSucceeded
