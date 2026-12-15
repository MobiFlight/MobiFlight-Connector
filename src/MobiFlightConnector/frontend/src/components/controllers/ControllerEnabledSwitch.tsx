import { Switch } from "@/components/ui/switch"
import { getControllerType } from "@/lib/controller"
import messageExchange from "@/lib/messageExchange"
import { Controller } from "@/types/controller"
import { useTranslation } from "react-i18next"

// Arcaze controllers can't be disabled yet (issue #1694)
const canBeDisabled = (controller: Controller) =>
  ["MobiFlight", "Joystick", "Midi", "SerialPort"].includes(
    getControllerType(controller.Serial),
  )

type ControllerEnabledSwitchProps = {
  controller: Controller
}

const ControllerEnabledSwitch = ({
  controller,
}: ControllerEnabledSwitchProps) => {
  const { t } = useTranslation("controller-management")

  if (!canBeDisabled(controller)) return null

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
