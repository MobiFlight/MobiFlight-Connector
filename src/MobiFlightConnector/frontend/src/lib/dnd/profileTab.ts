import {
  CollisionDetector,
  CollisionPriority,
  CollisionType,
  DragOperation,
  Modifier,
} from "@dnd-kit/abstract"
import { Coordinates } from "@dnd-kit/geometry"

// Keeps tab drags apart from config item drags
export const PROFILE_TAB_DRAG_TYPE = "profile-tab"

export const isProfileTabDrag = (operation: DragOperation) =>
  operation.source?.type === PROFILE_TAB_DRAG_TYPE

/** Moves profile tabs only horizontally */
export class RestrictProfileTabToHorizontalAxis extends Modifier {
  public apply(operation: DragOperation): Coordinates {
    const { transform, position } = operation
    if (this.disabled || !isProfileTabDrag(operation)) return transform

    return {
      x: position.current.x - position.initial.x,
      y: 0,
    }
  }
}

const getTranslateX = (element: Element): number => {
  const { transform } = getComputedStyle(element)
  if (!transform || transform === "none") return 0
  return new DOMMatrixReadOnly(transform).m41
}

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
  const isDraggedTab = source?.element === element
  const initialRect = dragOperation.shape?.initial.boundingRectangle
  let left: number, right: number, top: number, bottom: number
  if (isDraggedTab && initialRect) {
    ;({ left, right, top, bottom } = initialRect)
  } else {
    const rect = element.getBoundingClientRect()
    const translateX = getTranslateX(element)
    left = rect.left - translateX
    right = rect.right - translateX
    top = rect.top
    bottom = rect.bottom
  }

  if (
    position.x < left ||
    position.x > right ||
    position.y < top ||
    position.y > bottom
  ) {
    return null
  }

  const centerX = left + (right - left) / 2
  const centerY = top + (bottom - top) / 2
  const distance = Math.hypot(position.x - centerX, position.y - centerY)

  return {
    id: droppable.id,
    value: 1 / Math.max(distance, 1),
    type: CollisionType.PointerIntersection,
    priority: CollisionPriority.High,
  }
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
