import {
  CollisionDetector,
  CollisionPriority,
  CollisionType,
} from "@dnd-kit/abstract"
import { getTableBodyPointer } from "./visible-table-body"

/** Collides when the pointer is over the table body, see getTableBodyPointer */
export const visibleTableBodyIntersection: CollisionDetector = ({
  dragOperation,
  droppable,
}) => {
  const pointer = dragOperation.position.current
  const element = (droppable as unknown as { element?: Element }).element
  if (!pointer || !element) return null
  if (!getTableBodyPointer(element, pointer)) return null

  return {
    id: droppable.id,
    value: 1,
    type: CollisionType.PointerIntersection,
    priority: CollisionPriority.Low,
  }
}
