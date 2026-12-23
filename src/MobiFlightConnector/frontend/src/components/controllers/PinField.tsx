import ComboBox from "@/components/ComboBox"
import { Label } from "@/components/ui/label"
import { BoardPin } from "@/types/controller"

/** The same for every pin of a device */
export type PinOptions = {
  /** The pins of the board that work for the device */
  pins: BoardPin[]
  /** The pins no device uses, not even the edited one; the others can't be selected */
  freePins: BoardPin[]
  disabled: boolean
}

type PinFieldProps = PinOptions & {
  id: string
  label: string
  /** The number of the selected pin */
  value: string
  onChange: (value: string) => void
}

/** Selects a pin of the board for a device */
const PinField = ({
  id,
  label,
  value,
  pins,
  freePins,
  disabled,
  onChange,
}: PinFieldProps) => (
  <div className="flex flex-col gap-2">
    <Label htmlFor={id}>{label}</Label>
    <ComboBox
      id={id}
      items={pins}
      selected={pins.find((pin) => `${pin.Pin}` === value)}
      getValue={(pin) => `${pin.Pin}`}
      getLabel={(pin) => pin.Name}
      isSelected={(pin, selected) => pin.Pin === selected?.Pin}
      // selecting the current pin again would clear it
      setSelected={(pin) => pin && onChange(`${pin.Pin}`)}
      disabled={disabled}
      isItemDisabled={(pin) =>
        !freePins.includes(pin) && `${pin.Pin}` !== value
      }
      align="start"
    />
  </div>
)

export default PinField
