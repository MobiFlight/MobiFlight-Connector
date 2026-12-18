import {
  Collision,
  CollisionDetector,
  CollisionPriority,
  CollisionType,
  UniqueIdentifier,
} from "@dnd-kit/abstract"
import { Coordinates } from "@dnd-kit/geometry"
import { getTableBodyPointer } from "./visible-table-body"

export interface Edges {
  left: number
  right: number
  top: number
  bottom: number
}

/** The element's box without its own translate on the given axis */
export const getUntransformedEdges = (
  element: Element,
  axis: "x" | "y",
): Edges => {
  const { left, right, top, bottom } = element.getBoundingClientRect()
  const { transform } = getComputedStyle(element)
  if (!transform || transform === "none") return { left, right, top, bottom }

  const matrix = new DOMMatrixReadOnly(transform)
  return axis === "x"
    ? { left: left - matrix.m41, right: right - matrix.m41, top, bottom }
    : { left, right, top: top - matrix.m42, bottom: bottom - matrix.m42 }
}

/** Pointer collision against fixed edges, closer to the center wins */
export const getPointerCollision = (
  id: UniqueIdentifier,
  pointer: Coordinates,
  { left, right, top, bottom }: Edges,
): Collision | null => {
  if (
    pointer.x < left ||
    pointer.x > right ||
    pointer.y < top ||
    pointer.y > bottom
  ) {
    return null
  }

  const centerX = left + (right - left) / 2
  const centerY = top + (bottom - top) / 2
  const distance = Math.hypot(pointer.x - centerX, pointer.y - centerY)

  return {
    id,
    value: 1 / Math.max(distance, 1),
    type: CollisionType.PointerIntersection,
    priority: CollisionPriority.High,
  }
}

export const untransformedPointerIntersection: CollisionDetector = ({
  dragOperation,
  droppable,
}) => {
  const position = dragOperation.position.current
  const element = (droppable as unknown as { element?: Element }).element
  if (!position || !element) return null
  // Only the visible rows count, rows outside are rendered but cannot be seen
  const pointer = getTableBodyPointer(element, position)
  if (!pointer) return null

  return getPointerCollision(
    droppable.id,
    pointer,
    getUntransformedEdges(element, "y"),
  )
}
