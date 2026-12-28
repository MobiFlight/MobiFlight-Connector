export const OWN_VALUE_PLACEHOLDER = "$"

type PlaceholderColor = {
  // coloured bar below the symbol, on the chip and on the display cell
  bar: string
  chip: string
  cell: string
}

// index 0 is "$", the config references follow in order (Figma order)
export const PLACEHOLDER_COLORS: PlaceholderColor[] = [
  {
    bar: "border-b-cfgoutput",
    chip: "bg-cfgoutput/15",
    cell: "bg-cfgoutput/30",
  },
  {
    bar: "border-b-amber-600",
    chip: "bg-amber-100 dark:bg-amber-600/25",
    cell: "bg-amber-600/30",
  },
  {
    bar: "border-b-teal-600",
    chip: "bg-teal-50 dark:bg-teal-600/25",
    cell: "bg-teal-600/30",
  },
  {
    bar: "border-b-primary",
    chip: "bg-primary/10 dark:bg-primary/25",
    cell: "bg-primary/30",
  },
  {
    bar: "border-b-violet-600",
    chip: "bg-violet-100 dark:bg-violet-600/25",
    cell: "bg-violet-600/30",
  },
  {
    bar: "border-b-rose-600",
    chip: "bg-rose-100 dark:bg-rose-600/25",
    cell: "bg-rose-600/30",
  },
  {
    bar: "border-b-emerald-600",
    chip: "bg-emerald-100 dark:bg-emerald-600/25",
    cell: "bg-emerald-600/30",
  },
  {
    bar: "border-b-orange-600",
    chip: "bg-orange-100 dark:bg-orange-600/25",
    cell: "bg-orange-600/30",
  },
]

const getPlaceholderColor = (colorIndex: number) =>
  PLACEHOLDER_COLORS[colorIndex % PLACEHOLDER_COLORS.length]

export const getPlaceholderChipClasses = (colorIndex: number) => {
  const color = getPlaceholderColor(colorIndex)
  return `${color.bar} ${color.chip}`
}

export const getPlaceholderCellClasses = (colorIndex: number) => {
  const color = getPlaceholderColor(colorIndex)
  return `${color.bar} ${color.cell}`
}

// based on the position in the full list (inactive ones included),
// so switching a reference off doesn't shift the colours of the others
export const getReferenceColorIndex = (referenceIndex: number) =>
  referenceIndex + 1
