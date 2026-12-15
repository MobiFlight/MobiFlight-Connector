import { CollisionDetector, DragOperation } from "@dnd-kit/abstract"
import {
  getPointerCollision,
  getUntransformedEdges,
} from "@/lib/dnd-kit/untransformed-pointer-intersection"

// Keeps tab drags apart from config item drags
export const PROFILE_TAB_DRAG_TYPE = "profile-tab"

export const isProfileTabDrag = (operation: DragOperation) =>
  operation.source?.type === PROFILE_TAB_DRAG_TYPE

/** Pointer collision that ignores the tab shift, avoids flicker */
export const profileTabPointerIntersection: CollisionDetector = ({
  dragOperation,
  droppable,
}) => {
  const position = dragOperation.position.current
  const element = (droppable as unknown as { element?: Element }).element
  if (!position || !element) return null

  // Use the original slot of the dragged tab
  const source = dragOperation.source as unknown as { element?: Element } | null
  const initialRect = dragOperation.shape?.initial.boundingRectangle
  const edges =
    source?.element === element && initialRect
      ? initialRect
      : getUntransformedEdges(element, "x")

  return getPointerCollision(droppable.id, position, edges)
}

/** How far a tab moves aside, same idea as the table rows */
export const getProfileTabShiftX = (
  index: number,
  activeIndex: number,
  overIndex: number,
  activeWidth: number,
) => {
  if (activeIndex < 0 || overIndex < 0 || activeIndex === overIndex) return 0
  if (overIndex > activeIndex) {
    return index > activeIndex && index <= overIndex ? -activeWidth : 0
  }
  return index >= overIndex && index < activeIndex ? activeWidth : 0
}
