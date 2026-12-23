import FirmwareJobProgress from "@/components/controllers/FirmwareJobProgress"
import FirmwareJobSucceeded from "@/components/controllers/FirmwareJobSucceeded"
import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import { Button } from "@/components/ui/button"
import { updateFirmware } from "@/lib/controller"
import {
  SUCCEEDED_FIRMWARE_JOB_DURATION,
  useSucceededFirmwareJobs,
} from "@/lib/hooks/useSucceededFirmwareJobs"
import { Controller, FirmwareJobStep } from "@/types/controller"
import { useEffect, useState } from "react"
import { useTranslation } from "react-i18next"
import { useLocation, useNavigate } from "react-router"

type DeviceConfigurationStatusProps = {
  controller: Controller
}

/** The firmware job of the controller and its result, or the offer to update outdated firmware */
const DeviceConfigurationStatus = ({
  controller,
}: DeviceConfigurationStatusProps) => {
  const { t } = useTranslation("controller-management")
  const navigate = useNavigate()
  const succeededFirmwareJobs = useSucceededFirmwareJobs()

  // An install finishes before this view opens, so its success comes with the navigation.
  // The browser keeps the state on reload and when going back, so it is cleared right away.
  const { pathname, state } = useLocation()
  const [installedStep, setInstalledStep] = useState(
    (state as { succeededStep?: FirmwareJobStep } | null)?.succeededStep,
  )
  useEffect(() => {
    if (!installedStep) return
    navigate(pathname, { replace: true, state: null })
    const timer = setTimeout(
      () => setInstalledStep(undefined),
      SUCCEEDED_FIRMWARE_JOB_DURATION,
    )
    return () => clearTimeout(timer)
  }, [installedStep, pathname, navigate])

  const job = controller.FirmwareJob
  const uploadFailed = !!job?.Failed && job.Step === "UploadDeviceConfiguration"
  const succeededStep =
    installedStep ?? succeededFirmwareJobs[controller.Serial]

  if (job && !job.Failed)
    return (
      <FirmwareJobProgress job={job} label={controller.Name} className="w-72" />
    )

  if (succeededStep) return <FirmwareJobSucceeded step={succeededStep} />

  if (uploadFailed)
    return (
      <span role="status" className="text-destructive text-sm">
        {t(
          "ControllerManagement.FirmwareJob.Steps.UploadDeviceConfiguration.Failed",
        )}
      </span>
    )

  if (controller.Firmware?.UpdateAvailable)
    return (
      <div role="status" className="flex flex-row items-center gap-4">
        <span className="text-sm">
          {t("ControllerManagement.DeviceConfiguration.FirmwareOutdated", {
            version: controller.Firmware.Current,
          })}
        </span>
        <Button
          variant="secondary"
          size="sm"
          onClick={() => updateFirmware(controller.Serial)}
        >
          <FirmwareActionIcon action="Update" />
          {t("ControllerManagement.Details.UpdateFirmware")}
        </Button>
      </div>
    )

  return null
}

export default DeviceConfigurationStatus
