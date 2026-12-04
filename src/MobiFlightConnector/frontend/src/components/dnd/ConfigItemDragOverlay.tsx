import { DragOverlay, useDragDropManager } from "@dnd-kit/react"
import { useComputed } from "@dnd-kit/react/hooks"
import { isOverTable } from "@/lib/dnd-kit/is-over-table"
import { useConfigItemDragContext } from "@/lib/hooks/useConfigItemDragContext"
import ConfigItemTabDragOverlay from "./ConfigItemTabDragOverlay"
import { cn } from "@/lib/utils"
import { PROFILE_TAB_DRAG_TYPE } from "@/lib/dnd/profileTab"
import ConfigItemTableDragOverlay from "./ConfigItemTableDragOverlay"

export function ConfigItemDragOverlay() {
  const { dragState } = useConfigItemDragContext()
  const manager = useDragDropManager()

  // Read from the library, so the overlay changes as soon as the pointer
  // crosses the table edge, without waiting for the drag state to render
  const pointerOverTable = useComputed(
    () => (manager ? isOverTable(manager) : true),
    [manager],
  ).value

  // Simple boolean checks instead of complex object initialization
  const isDraggingWithItems =
    dragState?.ui.isDragging && (dragState?.items.draggedItems?.length ?? 0) > 0
  const isInsideTable = dragState?.ui.isDragging ? pointerOverTable : true

  return (
    // Profile tabs have no overlay
    <DragOverlay
      className="cursor-grabbing"
      disabled={(source) => source?.type === PROFILE_TAB_DRAG_TYPE}
    >
      {isDraggingWithItems && (
        <div>
          {isInsideTable ? (
            <ConfigItemTableDragOverlay
              data-testid="config-item-drag-overlay-inside-table"
              items={dragState?.items.draggedItems ?? []}
            />
          ) : (
            <ConfigItemTabDragOverlay
              data-testid="config-item-drag-overlay-outside-table"
              className={cn(
                "transition-all duration-300 ease-in-out",
                isInsideTable ? "scale-0 opacity-0" : "opacity-100",
              )}
              items={dragState?.items.draggedItems ?? []}
            />
          )}
        </div>
      )}
    </DragOverlay>
  )
}
