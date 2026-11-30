import { cn } from "@/lib/utils"
import { Preset, XplanePreset } from "@/types/preset"
import { forwardRef } from "react"
import { PresetListItemProps } from "@/components/wizard/common/VirtualPresetList"

type HubHopPresetListItemProps = PresetListItemProps<Preset | XplanePreset>

export const PresetListItem = forwardRef<
  HTMLDivElement,
  HubHopPresetListItemProps
>(
  (
    { preset, isSelected, setSelectedPreset }: HubHopPresetListItemProps,
    ref,
  ) => {
    return (
      <div
        ref={ref}
        role="listitem"
        className={cn(
          "bg-accent/25 hover:bg-accent/50 border-background flex cursor-pointer flex-row justify-between gap-2 rounded-md border-2 px-2 pt-0.5 pb-1.5",
          isSelected && "bg-primary/20 border-primary border-2",
        )}
        onClick={() => setSelectedPreset(preset)}
      >
        <div className="flex flex-col">
          <div className="text-sm font-semibold">{preset.label}</div>
          <div className="text-muted-foreground text-xs/3">
            {preset.description ?? "-"}
          </div>
        </div>
        <div className="flex flex-col justify-items-end px-2">
          <div className="text-right text-sm/5 font-semibold">
            {preset.system}
          </div>
          <div className="text-muted-foreground text-right text-xs/3">
            {preset.aircraft}
          </div>
        </div>
      </div>
    )
  },
)
