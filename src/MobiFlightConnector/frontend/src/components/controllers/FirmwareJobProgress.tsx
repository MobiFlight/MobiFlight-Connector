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
 * The steps of a running firmware job: finished steps are filled, the current one pulses.
 * The firmware tools report no progress within a step.
 */
const FirmwareJobProgress = ({
  job,
  label,
  className,
}: FirmwareJobProgressProps) => {
  const { t } = useTranslation("controller-management")
  const stepWidth = 100 / job.StepCount
  const finishedWidth = (job.StepNumber - 1) * stepWidth
  const text = t("ControllerManagement.FirmwareJob.Progress", {
    number: job.StepNumber,
    count: job.StepCount,
    step: t(`ControllerManagement.FirmwareJob.Steps.${job.Step}.Running`),
  })

  return (
    <div className={cn("flex flex-col gap-1.5", className)}>
      <div
        role="progressbar"
        aria-label={label}
        aria-valuemin={0}
        aria-valuemax={job.StepCount}
        aria-valuenow={job.StepNumber - 1}
        aria-valuetext={text}
        className="bg-secondary relative h-1.5 w-full overflow-hidden rounded-full"
      >
        <div
          className="bg-primary absolute inset-y-0 left-0"
          style={{ width: `${finishedWidth}%` }}
        />
        <div
          className="bg-primary/60 absolute inset-y-0 motion-safe:animate-pulse"
          style={{ left: `${finishedWidth}%`, width: `${stepWidth}%` }}
        />
      </div>
      <span className="text-muted-foreground text-sm" aria-live="polite">
        {text}
      </span>
    </div>
  )
}

export default FirmwareJobProgress
