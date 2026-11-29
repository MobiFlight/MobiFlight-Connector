import { Plugin } from "@dnd-kit/abstract"
import { DragDropManager } from "@dnd-kit/dom"
import type { Coordinates } from "@dnd-kit/geometry"

/**
 * After a target change the library pauses collision detection until React has
 * rendered. Pointer moves during that pause are not checked, so if the pointer
 * then stops, the target stays wrong until the next move. This checks the
 * target again when the pause ends, but only if the pointer moved meanwhile.
 */
export class RecheckTargetAfterRender extends Plugin<DragDropManager> {
  constructor(manager: DragDropManager) {
    super(manager)

    let pointerWhenPaused: Coordinates | null = null

    this.registerEffect(() => {
      const { collisionObserver, dragOperation } = this.manager
      const paused = collisionObserver.disabled
      if (!dragOperation.status.dragging) {
        pointerWhenPaused = null
        return
      }

      const pointer = { ...dragOperation.position.current }
      if (paused) {
        pointerWhenPaused ??= pointer
        return
      }

      const moved =
        pointerWhenPaused !== null &&
        (pointerWhenPaused.x !== pointer.x || pointerWhenPaused.y !== pointer.y)
      pointerWhenPaused = null
      if (moved) queueMicrotask(() => collisionObserver.forceUpdate())
    })
  }
}
