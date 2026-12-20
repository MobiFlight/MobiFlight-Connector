import { Button } from "@/components/ui/button"
import {
  Card,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { useControllerStore } from "@/stores/controllerStore"
import { IconChevronLeft } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"
import { useNavigate, useParams } from "react-router"

/** Edits the device configuration of the controller in the route. For now only the place the install leads to (issue #1694). */
const DeviceConfigurationEditor = () => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-configuration-editor")
  const navigate = useNavigate()
  const { serial } = useParams()
  const controller = useControllerStore((state) =>
    state.allControllers.find((c) => c.Serial === serial),
  )

  return (
    <Card
      className="flex grow flex-col border-none shadow-none"
      data-testid="device-configuration-editor"
    >
      <CardHeader>
        <div className="flex flex-row items-start gap-2">
          <Button
            variant="ghost"
            size="icon"
            onClick={() => navigate(`/controllers/${serial}`)}
          >
            <IconChevronLeft />
            <span className="sr-only">{t("Dialog.General.GoBack")}</span>
          </Button>
          <div className="flex flex-col gap-2">
            <CardTitle>
              <h2>{t("ControllerManagement.DeviceConfiguration.Title")}</h2>
            </CardTitle>
            <CardDescription>{controller?.Name ?? serial}</CardDescription>
          </div>
        </div>
      </CardHeader>
    </Card>
  )
}

export default DeviceConfigurationEditor
