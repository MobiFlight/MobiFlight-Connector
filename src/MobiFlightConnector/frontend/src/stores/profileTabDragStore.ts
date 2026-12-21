import { create } from "zustand"

/**
 * A profile tab drag, null when no tab is dragged
 */
export interface TabDragState {
  index: number // Index of the dragged tab
  width: number // Measured once when the drag starts
}

interface ProfileTabDragStoreState {
  tabDrag: TabDragState | null
}

interface ProfileTabDragStoreActions {
  setTabDrag: (tabDrag: TabDragState | null) => void
}

// Kept in a store like the tab order, so clearing it on drop
// renders together with the new order and the tabs do not jump
export const useProfileTabDragStore = create<
  ProfileTabDragStoreState & ProfileTabDragStoreActions
>((set) => ({
  tabDrag: null,
  setTabDrag: (tabDrag) => set({ tabDrag }),
}))
