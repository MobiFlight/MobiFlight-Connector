import type { DragDropManager } from "@dnd-kit/dom"
import { getTableBodyPointer } from "./visible-table-body"

/**
 * Whether the pointer is over the config item table right now.
 * It uses the pointer position instead of the drop target, because the
 * library updates the target only after React has rendered, which can be late.
 * Reading the position inside a modifier also makes the library recompute the
 * transform on every pointer move.
 */
export const isOverTable = (manager: DragDropManager): boolean => {
  const pointer = manager.dragOperation.position.current
  const table = document.querySelector("[data-table-scroll-container]")
  return table !== null && getTableBodyPointer(table, pointer) !== null
}
