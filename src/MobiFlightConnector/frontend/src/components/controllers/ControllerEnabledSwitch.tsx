import { Switch } from "@/components/ui/switch"
import { canBeDisabled } from "@/lib/controller"
import messageExchange from "@/lib/messageExchange"
import { Controller } from "@/types/controller"
import { useTranslation } from "react-i18next"

type ControllerEnabledSwitchProps = {
  controller: Controller
}

const ControllerEnabledSwitch = ({
  controller,
}: ControllerEnabledSwitchProps) => {
  const { t } = useTranslation("controller-management")

  if (!canBeDisabled(controller.Serial)) return null

  const updateControllerEnabled = (enabled: boolean) => {
    messageExchange.publish({
      key: "CommandUpdateControllerSettings",
      payload: { Serial: controller.Serial, Enabled: enabled },
    })
  }

  return (
    <Switch
      checked={controller.Enabled !== false}
      aria-label={t("ControllerManagement.EnableController", {
        name: controller.Name,
      })}
      onCheckedChange={updateControllerEnabled}
    />
  )
}

export default ControllerEnabledSwitch
