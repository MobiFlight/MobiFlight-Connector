import { Label } from "@/components/ui/label"
import { Switch } from "@/components/ui/switch"
import messageExchange from "@/lib/messageExchange"
import { useSettingsStore } from "@/stores/settingsStore"
import Settings from "@/types/settings"
import { useTranslation } from "react-i18next"

type SupportSetting = "EnableJoystickSupport" | "EnableMidiSupport"

const supportSwitches: { setting: SupportSetting; labelKey: string }[] = [
  {
    setting: "EnableJoystickSupport",
    labelKey: "ControllerManagement.Support.Joystick",
  },
  {
    setting: "EnableMidiSupport",
    labelKey: "ControllerManagement.Support.Midi",
  },
]

// Temporary location in the page header; these global settings will likely move (issue #1694)
const ControllerSupportSwitches = () => {
  const { t } = useTranslation("controller-management")
  const settings = useSettingsStore((state) => state.settings)
  const setSettings = useSettingsStore((state) => state.setSettings)

  if (!settings) return null

  const updateSupport = (setting: SupportSetting, enabled: boolean) => {
    const updatedSettings: Settings = { ...settings, [setting]: enabled }
    setSettings(updatedSettings)
    messageExchange.publish({
      key: "CommandUpdateSettings",
      payload: { Settings: updatedSettings },
    })
  }

  return (
    <div className="flex flex-col items-end gap-2">
      {supportSwitches.map(({ setting, labelKey }) => (
        <div key={setting} className="flex flex-row items-center gap-2">
          <Label htmlFor={`controller-support-${setting}`}>{t(labelKey)}</Label>
          <Switch
            id={`controller-support-${setting}`}
            checked={settings[setting]}
            onCheckedChange={(checked) => updateSupport(setting, checked)}
          />
        </div>
      ))}
    </div>
  )
}

export default ControllerSupportSwitches
