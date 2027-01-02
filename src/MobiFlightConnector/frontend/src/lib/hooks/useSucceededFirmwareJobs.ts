import { useAppMessage } from "@/lib/hooks/appMessage"
import { FirmwareJobStep } from "@/types/controller"
import { FirmwareJobFinished } from "@/types/messages"
import { useState } from "react"

/** How long the success of a firmware job shows before the controller shows its normal state again */
export const SUCCEEDED_FIRMWARE_JOB_DURATION = 3000

/**
 * The firmware jobs that succeeded a moment ago, by the serial of the controller after the job.
 * Only jobs that finish while the component is shown count.
 */
export const useSucceededFirmwareJobs = () => {
  const [succeededJobs, setSucceededJobs] = useState<
    Record<string, FirmwareJobStep>
  >({})

  useAppMessage("FirmwareJobFinished", (message) => {
    const { ControllerSerial, Step } = message.payload as FirmwareJobFinished
    setSucceededJobs((jobs) => ({ ...jobs, [ControllerSerial]: Step }))
    setTimeout(
      () =>
        setSucceededJobs((jobs) => {
          const others = { ...jobs }
          delete others[ControllerSerial]
          return others
        }),
      SUCCEEDED_FIRMWARE_JOB_DURATION,
    )
  })

  return succeededJobs
}
