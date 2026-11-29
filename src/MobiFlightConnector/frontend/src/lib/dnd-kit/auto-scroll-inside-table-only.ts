import { Plugin } from "@dnd-kit/abstract"
import { AutoScroller, DragDropManager } from "@dnd-kit/dom"
import { isOverTable } from "./is-over-table"

/**
 * Stops auto scrolling as soon as the pointer leaves the table.
 * Without it the library keeps scrolling the list while the pointer is above
 * the table, and the constant re-renders delay the target update.
 */
export class AutoScrollInsideTableOnly extends Plugin<DragDropManager> {
  constructor(manager: DragDropManager) {
    super(manager)

    this.registerEffect(() => {
      const autoScroller = this.manager.registry.plugins.get(AutoScroller)
      if (!autoScroller) return

      const dragging = this.manager.dragOperation.status.dragging
      if (!dragging || isOverTable(this.manager)) autoScroller.enable()
      else autoScroller.disable()
    })
  }
}
