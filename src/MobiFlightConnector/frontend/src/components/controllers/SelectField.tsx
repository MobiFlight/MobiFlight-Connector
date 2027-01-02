import ComboBox from "@/components/ComboBox"
import { Label } from "@/components/ui/label"

export type SelectOption = {
  value: string
  label: string
  /** Shown, but it can't be selected */
  disabled?: boolean
}

type SelectFieldProps = {
  id: string
  label: string
  options: SelectOption[]
  /** The value of the selected option */
  value: string
  onChange: (value: string) => void
  disabled: boolean
}

/** Selects one of a few options for a setting of a device */
const SelectField = ({
  id,
  label,
  options,
  value,
  onChange,
  disabled,
}: SelectFieldProps) => (
  <div className="flex flex-col gap-2">
    <Label htmlFor={id}>{label}</Label>
    <ComboBox
      id={id}
      variant="nofilter"
      widthClass="w-72"
      items={options}
      selected={options.find((option) => option.value === value)}
      getValue={(option) => option.value}
      getLabel={(option) => option.label}
      isSelected={(option, selected) => option.value === selected?.value}
      // selecting the current option again would clear it
      setSelected={(option) => option && onChange(option.value)}
      isItemDisabled={(option) => !!option.disabled}
      disabled={disabled}
      align="start"
    />
  </div>
)

export default SelectField
