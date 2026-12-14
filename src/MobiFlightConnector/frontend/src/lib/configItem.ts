import { IConfigItem, OutputConfigItem } from "@/types/config"

// Same rule as OutputConfigItem.HasInputAction in the backend:
// a controller means the item drives an output device, even if stale input configs exist (issue 3682).
export const hasInputAction = (item: IConfigItem) => {
  const outputItem = item as OutputConfigItem
  const hasInputConfig =
    outputItem.ButtonInputConfig != null || outputItem.AnalogInputConfig != null
  return outputItem.Controller == null && hasInputConfig
}
