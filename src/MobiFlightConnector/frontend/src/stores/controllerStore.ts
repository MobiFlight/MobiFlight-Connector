import { Controller, vJoyDefinition } from "@/types/controller"
import { create } from "zustand"

interface ControllerState {
  /** Connected and enabled controllers, the ones usable in configs */
  controllers: Controller[] | []
  /** All known controllers, including disabled and disconnected ones */
  allControllers: Controller[] | []
  setControllers: (controllers: Controller[]) => void
}

const isUsable = (controller: Controller) =>
  controller.Connected !== false && controller.Enabled !== false

export const useControllerStore = create<ControllerState>((set) => ({
  controllers: [],
  allControllers: [],
  setControllers: (controllers) =>
    set({
      controllers: controllers.filter(isUsable),
      allControllers: controllers,
    }),
}))

interface VJoyControllerState {
  vJoyDefinitions: vJoyDefinition[] | []
  setVJoyDefinitions: (vJoyDefinitions: vJoyDefinition[]) => void
}

export const useVJoyControllerStore = create<VJoyControllerState>((set) => ({
  vJoyDefinitions: [],
  setVJoyDefinitions: (vJoyDefinitions) =>
    set({ vJoyDefinitions: vJoyDefinitions }),
}))
