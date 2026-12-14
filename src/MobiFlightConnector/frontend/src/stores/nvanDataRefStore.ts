import { create } from "zustand"

// One entry of the NVAN A320 Professional dataref catalog
export type NvanDataRefDefinition = {
  Name: string
  Description: string
  Panel: string
  // bool, int, float or string
  DataType: string
  // pushbutton, switch, rotary, encoder, analog, light, service, failure, output, gate or command
  Kind: string
  CanRead: boolean
  CanWrite: boolean
  Momentary: boolean
  Command: boolean
}

interface NvanDataRefState {
  dataRefs: Record<string, NvanDataRefDefinition>
  setDataRefs: (dataRefs: Record<string, NvanDataRefDefinition>) => void
}

export const useNvanDataRefStore = create<NvanDataRefState>((set) => ({
  dataRefs: {},
  setDataRefs: (dataRefs) => set({ dataRefs }),
}))
