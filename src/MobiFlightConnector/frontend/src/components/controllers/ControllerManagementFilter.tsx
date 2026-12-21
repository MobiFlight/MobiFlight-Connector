import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { ControllerType } from "@/types/config"
import { useTranslation } from "react-i18next"

export type ControllerTypeFilter = ControllerType | "all"

export interface ControllerManagementFilterProps {
  availableTypes: ControllerType[]
  activeType: ControllerTypeFilter
  onTypeChange: (type: ControllerTypeFilter) => void
  searchText: string
  onSearchTextChange: (text: string) => void
}

const filterTypes: ControllerType[] = [
  "MobiFlight",
  "Joystick",
  "Midi",
  "Arcaze",
]

const ControllerManagementFilter = ({
  availableTypes,
  activeType,
  onTypeChange,
  searchText,
  onSearchTextChange,
}: ControllerManagementFilterProps) => {
  const { t } = useTranslation("controller-management")
  const searchPlaceholder = t("ControllerManagement.Filter.SearchPlaceholder")

  const options = [
    { label: t("General.Filter.All"), value: "all" as const, enabled: true },
    ...filterTypes.map((type) => ({
      label: t(`ControllerManagement.Filter.${type}`),
      value: type,
      enabled: availableTypes.includes(type),
    })),
  ]

  return (
    <div className="flex flex-row flex-wrap items-center gap-2 pb-2">
      <Input
        className="h-8 w-48 md:w-64"
        placeholder={searchPlaceholder}
        aria-label={searchPlaceholder}
        value={searchText}
        onChange={(e) => onSearchTextChange(e.target.value)}
      />
      {options.map((option) => (
        <Button
          key={option.value}
          className="h-8 px-3 text-sm"
          variant={activeType === option.value ? "default" : "outline"}
          aria-pressed={activeType === option.value}
          disabled={!option.enabled}
          onClick={() => onTypeChange(option.value)}
        >
          {option.label}
        </Button>
      ))}
    </div>
  )
}

export default ControllerManagementFilter
