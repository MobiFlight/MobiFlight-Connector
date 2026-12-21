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

  // A dragged tab past the first or last tab still lands there,
  // a config item has to be over the tab itself
  const isTabDrag = isProfileTabDrag(dragOperation)
  const isPastFirstTab =
    isTabDrag && droppable.data?.index === 0 && position.x < edges.left
  const isPastLastTab =
    isTabDrag && droppable.data?.isLast === true && position.x > edges.right
  const pointer = isPastFirstTab
    ? { ...position, x: edges.left }
    : isPastLastTab
      ? { ...position, x: edges.right }
      : position

  return getPointerCollision(droppable.id, pointer, edges)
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
