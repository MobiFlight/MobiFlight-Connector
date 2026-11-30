import type { Coordinates } from "@dnd-kit/geometry"

/**
 * Returns where the pointer is in the table body, or null when it is not over it.
 *
 * The virtualized table body is taller than its scroll container, so its own
 * rectangle reaches outside the visible table. Above the table always counts
 * as outside, so the user can reach the file tabs. Below the table counts as
 * inside while more rows are hidden below, so auto scrolling continues; the
 * pointer is then moved up to the last visible row.
 */
export const getTableBodyPointer = (
  element: Element,
  pointer: Coordinates,
): Coordinates | null => {
  const container = element.closest("[data-table-scroll-container]")
  if (!container) return null

  const visible = container.getBoundingClientRect()
  // The sticky header covers the top of the scroll container
  const headerBottom =
    container.querySelector("thead")?.getBoundingClientRect().bottom ??
    visible.top
  const top = Math.max(visible.top, headerBottom)
  const bodyBottom =
    container.querySelector("tbody")?.getBoundingClientRect().bottom ??
    visible.bottom
  const bottom = Math.max(visible.bottom, bodyBottom)

  if (
    pointer.x < visible.left ||
    pointer.x > visible.right ||
    pointer.y < top ||
    pointer.y > bottom
  ) {
    return null
  }

  return { x: pointer.x, y: Math.min(pointer.y, visible.bottom - 1) }
}
