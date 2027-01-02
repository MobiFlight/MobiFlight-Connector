import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

type NumberFieldProps = {
  id: string
  label: string
  value: number
  /** The highest number the firmware can store; the lowest one is 0 */
  max: number
  onChange: (value: number) => void
  disabled: boolean
}

/** Edits a whole number for a setting of a device */
const NumberField = ({
  id,
  label,
  value,
  max,
  onChange,
  disabled,
}: NumberFieldProps) => (
  <div className="flex flex-col gap-2">
    <Label htmlFor={id}>{label}</Label>
    <Input
      id={id}
      type="number"
      min={0}
      max={max}
      className="w-72"
      value={value}
      disabled={disabled}
      onChange={(e) => {
        const number = Math.trunc(Number(e.target.value))
        onChange(Math.min(Math.max(number, 0), max))
      }}
    />
  </div>
)

export default NumberField
