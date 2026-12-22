import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import { Button } from "@/components/ui/button"
import { updateFirmware } from "@/lib/controller"
import { Controller } from "@/types/controller"
import { useTranslation } from "react-i18next"

type UpdateAllFirmwareButtonProps = {
  controllers: Controller[]
}

/** Starts one firmware update job per outdated controller; a failed job is tried again */
const UpdateAllFirmwareButton = ({
  controllers,
}: UpdateAllFirmwareButtonProps) => {
  const { t } = useTranslation("controller-management")
  const isJobRunning = (controller: Controller) =>
    controller.FirmwareJob !== undefined && !controller.FirmwareJob.Failed
  const outdatedControllers = controllers.filter(
    (controller) =>
      controller.Firmware?.UpdateAvailable && !isJobRunning(controller),
  )

  if (outdatedControllers.length === 0) {
    if (!controllers.some(isJobRunning)) return null
    return (
      <Button className="h-8 px-3 text-sm" variant="outline" disabled>
        {t("ControllerManagement.List.Updating")}
      </Button>
    )
  }

  return (
    <Button
      // the same style as the filter buttons in the toolbar
      className="h-8 px-3 text-sm"
      variant="outline"
      onClick={() =>
        outdatedControllers.forEach((controller) =>
          updateFirmware(controller.Serial),
        )
      }
    >
      <FirmwareActionIcon action="Update" />
      {t("ControllerManagement.List.UpdateAll", {
        count: outdatedControllers.length,
      })}
    </Button>
  )
}

export default UpdateAllFirmwareButton
