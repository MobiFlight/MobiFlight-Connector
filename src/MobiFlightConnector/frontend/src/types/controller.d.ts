import { ControllerType } from "./config"

export type OutputDeviceType =
  | "Output"
  | "LedModule"
  | "LcdDisplay"
  | "Servo"
  | "Stepper"
  | "ShiftRegister"
  | "CustomDevice"
export type InputDeviceType = "Button" | "Encoder" | "AnalogInput"

export type Controller = {
  Name: string
  Vendor: string
  ProductId: string
  VendorId: string
  Type: ControllerType
  /** Only set in the controller list; undefined means detected */
  ConnectionStatus?: ConnectionStatus
  /** Only set in the controller list; undefined means enabled */
  Enabled?: boolean
  /** Only set in the controller list, for serial ports without MobiFlight firmware */
  Port?: string
  Serial: string
  ImageUrl: string | null
  certified: boolean
  /** Only set in the controller list, for MobiFlight controllers */
  Firmware?: ControllerFirmware
  Devices: DeviceReference[]
}

/** The firmware of a MobiFlight controller */
export type ControllerFirmware = {
  /** The version the firmware reports, e.g. "2.5.1" */
  Current: string | null
  /** The latest version for this board, from its board definition */
  Latest: string | null
  /** Whether MobiFlight can update the firmware to a newer version */
  UpdateAvailable: boolean
}

/** What MobiFlight sees of a controller; whether it is used is stored in Enabled */
export type ConnectionStatus =
  | "Detected"
  | "Disconnected"
  | "Busy"
  | "NotResponding"

export type ControllerBinding = {
  BoundController: Partial<Controller> | null
  Status: ControllerBindingStatus
  OriginalController: Partial<Controller>
}

export type CustomDeviceMessageType = {
  Id: number
  Label: string
  Description: string
}

export type StepperProfilePreset = {
  id: number
  Mode: number
  StepsPerRevolution: number
  Speed: number
  Acceleration: number
  BacklashCompensation: number
  Deactivate: boolean
}

export type DeviceCapability = {
  Pwm?: boolean | null
  Rows?: number | null
  Columns?: number | null
  Digits?: number | null
  Pins?: number | null
  Profile?: StepperProfilePreset | null
  AutoZero?: boolean | null
  MessageTypes?: CustomDeviceMessageType[] | null
}

export type DeviceReference = {
  Name: string
  Label: string
  Type: InputDeviceType | OutputDeviceType
  Capabilities?: DeviceCapability | null
}

export type ControllerBindingStatus =
  | "Match"
  | "AutoBind"
  | "Missing"
  | "RequiresManualBind"

export type vJoyDefinition = {
  Id: number
  Name: string
  Buttons: number
  Axis: VJoyAxisState
}

export type VJoyAxisState = {
  X: boolean
  Y: boolean
  Z: boolean
  RX: boolean
  RY: boolean
  RZ: boolean
}
