import { Button } from "@/components/ui/button"
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"
import { cn } from "@/lib/utils"
import { IconChevronDown, IconCheck } from "@tabler/icons-react"
import {
  Command,
  CommandInput,
  CommandList,
  CommandEmpty,
  CommandGroup,
  CommandItem,
} from "@/components/ui/command"
import { HTMLAttributes, useState } from "react"
import { useTranslation } from "react-i18next"

export type ComboBoxProps<T> = HTMLAttributes<HTMLElement> & {
  items: T[]
  selected?: T
  getValue: (item: T) => string
  getLabel: (item: T) => string
  isSelected: (item: T, selected?: T) => boolean
  setSelected: (item?: T) => void
  /** Items that are shown but can't be selected */
  isItemDisabled?: (item: T) => boolean
  placeholder?: string | null
  searchPlaceholder?: string | null
  noOptionsPlaceholder?: string | null
  disabled?: boolean
  widthClass?: string
  variant?: "default" | "nofilter"
  align?: "start" | "center" | "end"
}

const ComboBox = <T,>({
  items,
  selected,
  getValue,
  getLabel,
  isSelected,
  setSelected,
  isItemDisabled,
  placeholder,
  searchPlaceholder,
  noOptionsPlaceholder,
  disabled = false,
  widthClass = "w-50",
  variant = "default",
  align = "center",
  ...props
}: ComboBoxProps<T>) => {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)

  placeholder ??= t("General.ComboBox.Placeholder")
  searchPlaceholder ??= t("General.ComboBox.SearchPlaceholder")
  noOptionsPlaceholder ??= t("General.ComboBox.NoOptions")

  const selectedValue = selected ? getValue(selected) : ""

  const selectedInItems = items.find((item) => isSelected(item, selected))
  const label = selectedInItems ? getLabel(selectedInItems) : placeholder

  // Use substring matching instead of the default fuzzy filtering,
  // so the complete search string must be present in the item value.
  const filterByCaseInsensitiveSubstring = (_: string, search: string, keywords: string[] | undefined) => {
    return keywords?.some((keyword) => keyword.toLowerCase().includes(search.toLowerCase())) ? 1 : 0
  }

  const popoverContentMinWidth = widthClass.startsWith("w-")
    ? `min-${widthClass}`
    : "min-w-50"

  return (
    <Popover open={open} onOpenChange={setOpen} modal={true}>
      <PopoverTrigger asChild>
        <Button
          size="sm"
          variant="outline"
          role="combobox"
          aria-expanded={open}
          className={cn("h-8 justify-between", widthClass)}
          disabled={disabled}
          {...props}
        >
          <span
            className={cn(widthClass, "truncate text-left text-sm")}
            title={label}
          >
            {label}
          </span>
          <IconChevronDown className="opacity-50" />
        </Button>
      </PopoverTrigger>

      <PopoverContent
        className={cn(popoverContentMinWidth, "w-auto max-w-100 p-0")}
        align={align}
      >
        <Command filter={filterByCaseInsensitiveSubstring}>
          {variant === "default" && (
            <CommandInput placeholder={searchPlaceholder} className="h-9" />
          )}

          <CommandList>
            <CommandEmpty>{noOptionsPlaceholder}</CommandEmpty>

            <CommandGroup>
              {items.map((item) => {
                const itemValue = getValue(item)
                const itemLabel = getLabel(item)

                return (
                  <CommandItem
                  className="gap-1"
                    key={itemValue}
                    value={itemValue}
                    keywords={[itemLabel]}
                    disabled={isItemDisabled?.(item)}
                    onSelect={() => {
                      if (itemValue === selectedValue) {
                        setSelected(undefined)
                      } else {
                        setSelected(item)
                      }

                      setOpen(false)
                    }}
                  >
                    <span className="truncate text-sm">{itemLabel}</span>
                    <IconCheck
                      className={cn(
                        "ml-auto",
                        isSelected(item, selected)
                          ? "opacity-100"
                          : "opacity-0",
                      )}
                    />
                  </CommandItem>
                )
              })}
            </CommandGroup>
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  )
}

export default ComboBox
