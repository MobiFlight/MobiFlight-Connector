import { Progress } from "@/components/ui/progress"
import { cn } from "@/lib/utils"
import { FirmwareJob } from "@/types/controller"
import { useTranslation } from "react-i18next"

type FirmwareJobProgressProps = {
  job: FirmwareJob
  /** Names the progress bar, e.g. the controller name */
  label: string
  className?: string
}

/**
 * The steps of a running firmware job: finished steps are filled and the current one counts as half done,
 * because the firmware tools report no progress within a step. The bar pulses while the job runs.
 */
const FirmwareJobProgress = ({
  job,
  label,
  className,
}: FirmwareJobProgressProps) => {
  const { t } = useTranslation("controller-management")
  const value = ((job.StepNumber - 0.5) / job.StepCount) * 100
  const text = t("ControllerManagement.FirmwareJob.Progress", {
    number: job.StepNumber,
    count: job.StepCount,
    step: t(`ControllerManagement.FirmwareJob.Steps.${job.Step}.Running`),
  })

  return (
    <div className={cn("flex flex-col gap-1.5", className)}>
      <Progress
        // only the filled part pulses, the indicator is the only child
        className="h-1.5 *:motion-safe:animate-pulse"
        value={value}
        aria-label={label}
        getValueLabel={() => text}
      />
      <span className="text-muted-foreground text-sm" aria-live="polite">
        {text}
      </span>
    </div>
  )
}

export default FirmwareJobProgress
