import { getPlaceholderChipClasses } from "@/components/wizard/common/placeholderColors"
import { Input } from "@/components/ui/input"
import { cn } from "@/lib/utils"

const CHIP_CLASSES =
  "flex size-7.5 shrink-0 items-center justify-center rounded-sm border-b-3 font-mono text-sm text-foreground"

type PlaceholderChipProps = React.ComponentProps<"span"> & {
  placeholder: string
  colorIndex: number
}

const PlaceholderChip = ({
  placeholder,
  colorIndex,
  className,
  ...props
}: PlaceholderChipProps) => {
  return (
    <span
      {...props}
      className={cn(
        CHIP_CLASSES,
        getPlaceholderChipClasses(colorIndex),
        className,
      )}
    >
      {placeholder}
    </span>
  )
}

type PlaceholderChipInputProps = React.ComponentProps<typeof Input> & {
  colorIndex: number
}

// editable chip, no length limit: input configs allow multi-character placeholders
export const PlaceholderChipInput = ({
  colorIndex,
  className,
  ...props
}: PlaceholderChipInputProps) => {
  return (
    <Input
      {...props}
      className={cn(
        CHIP_CLASSES,
        "border-x-0 border-t-0 px-0 py-0 text-center md:text-sm",
        getPlaceholderChipClasses(colorIndex),
        className,
      )}
    />
  )
}

export default PlaceholderChip
