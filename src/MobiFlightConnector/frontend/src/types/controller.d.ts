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
  /** USB product id as hex, e.g. "0042" */
  ProductId?: string
  /** USB vendor id as hex, e.g. "2341" */
  VendorId?: string
  Type: ControllerType
  /** Undefined means detected */
  ConnectionStatus?: ConnectionStatus
  /** Undefined means enabled */
  Enabled?: boolean
  /** False for a controller that can't be disabled, e.g. a board in bootloader mode; undefined means it can */
  CanBeDisabled?: boolean
  /** For serial ports without MobiFlight firmware */
  Port?: string
  Serial: string
  ImageUrl: string | null
  certified: boolean
  /** For MobiFlight controllers */
  Firmware?: ControllerFirmware
  /** The firmware job that runs or failed on this controller */
  FirmwareJob?: FirmwareJob
  /** For compatible boards: the firmware MobiFlight can install */
  FirmwareOptions?: FirmwareOption[]
  /** For MobiFlight controllers: the devices as the firmware stores them, with their pins */
  DeviceConfiguration?: DeviceConfiguration
  /** For MobiFlight controllers: the pins of the board, from its board definition */
  Pins?: BoardPin[]
  /** For MobiFlight controllers: how many devices of a type the board supports, from its board definition */
  ModuleLimits?: ModuleLimits
  /** For MobiFlight controllers: the custom devices the firmware supports; missing if there are none */
  CustomDeviceDefinitions?: CustomDeviceDefinition[]
  Devices: DeviceReference[]
}

export type BoardPin = {
  Pin: number
  /** The label on the board, e.g. "A0"; the pin number if it has none */
  Name: string
  isAnalog: boolean
  isPWM: boolean
  isI2C: boolean
}

export type ModuleLimits = {
  MaxButtons: number
  MaxOutputs: number
  MaxEncoders: number
  MaxAnalogInputs: number
  MaxServos: number
  MaxShifters: number
  MaxInputShifters: number
  MaxLedSegments: number
  MaxSteppers: number
  MaxLcdI2C: number
  MaxInputMultiplexer: number
  MaxCustomDevices: number
}

/** Describes a custom device that a firmware supports */
export type CustomDeviceDefinition = {
  Info: {
    Label: string
    /** Identifies the custom device, e.g. "KAV_FCU" */
    Type: string
    Author: string
  }
  Config: {
    /** The label of every pin the device needs */
    Pins: string[]
    /** A device with I2C has an address, e.g. "0x27", instead of pins */
    I2C?: { Enabled: boolean; Addresses: string[] }
    /** An additional setting as text, with its default value */
    Custom?: { Enabled: boolean; Value: string }
  }
}

/** The device configuration of a MobiFlight controller; pins are pin numbers as text, e.g. "22" */
export type DeviceConfiguration = {
  ModuleType: string
  ModuleName: string
  Items: FirmwareDevice[]
}

/** A device as the firmware stores it, with the field names of the backend */
export type FirmwareDevice = { Name: string } & (
  | { Type: "Button"; Pin: string }
  | { Type: "Encoder"; PinLeft: string; PinRight: string; EncoderType: string }
  | { Type: "AnalogInput"; Pin: string; Sensitivity: string }
  | {
      Type: "InputShiftRegister"
      LatchPin: string
      ClockPin: string
      DataPin: string
      NumModules: string
    }
  | {
      Type: "InputMultiplexer"
      DataPin: string
      NumBytes: string
      /** The 4 select pins all multiplexers of the controller share */
      Selector: { PinSx: string[] }
    }
  | { Type: "Output"; Pin: string }
  | {
      Type: "LedModule"
      ModelType: string
      DinPin: string
      ClsPin: string
      ClkPin: string
      Brightness: number
      NumModules: string
    }
  | {
      Type: "Stepper"
      Pin1: string
      Pin2: string
      Pin3: string
      Pin4: string
      BtnPin: string
      Mode: number
      Backlash: number
      Deactivate: boolean
      Profile: number
    }
  | { Type: "Servo"; DataPin: string }
  | { Type: "LcdDisplay"; Address: number; Cols: number; Lines: number }
  | {
      Type: "ShiftRegister"
      LatchPin: string
      ClockPin: string
      DataPin: string
      NumModules: string
    }
  | {
      Type: "CustomDevice"
      CustomType: string
      ConfiguredPins: string[]
      Config: string
    }
)

/** The firmware of a MobiFlight controller */
export type ControllerFirmware = {
  /** The version the firmware reports, e.g. "2.5.1" */
  Current: string | null
  /** The latest version for this board, from its board definition */
  Latest: string | null
  /** Whether MobiFlight can update the firmware to a newer version */
  UpdateAvailable: boolean
  /** Whether MobiFlight can remove the firmware, from the board definition */
  CanResetBoard: boolean
}

/** A firmware job runs its steps one after the other; a failed job stays until the user tries again */
export type FirmwareJob = {
  /** The serial of the controller the job started on, e.g. "PORT-COM5"; it stays when the controller gets its new serial */
  Serial: string
  /** The name of the controller when the job started, e.g. "Arduino Mega 2560" */
  Name: string
  /** The step that runs or failed */
  Step: FirmwareJobStep
  /** The number of that step, starting at 1 */
  StepNumber: number
  StepCount: number
  Failed: boolean
}

export type FirmwareJobStep =
  | "UpdateFirmware"
  | "InstallFirmware"
  | "ReconnectController"
  | "WaitForControllerConnect"
  | "UploadDeviceConfiguration"
  | "RemoveFirmware"
  | "ClearFirmwareInfo"

/** A firmware MobiFlight can install on a compatible microcontroller board */
export type FirmwareOption = {
  /** The MobiFlight type of the board definition: the firmware, e.g. "MobiFlight Mega" */
  MobiFlightType: string
  /** The friendly name of the board definition: the microcontroller board, e.g. "Arduino Mega 2560" */
  FriendlyName: string
  /** The firmware version that gets installed, e.g. "3.1.4" */
  Version: string
  /** Whether the firmware comes from MobiFlight ("Core"), a partner or the community */
  PartnerLevel: BoardPartnerLevel
  /** The project of a partner or community firmware, with its links; missing for MobiFlight firmware */
  Community?: Community
  /** The picture of the board, e.g. "/Boards/mobiflight_mega.png"; missing if it has none */
  ImageUrl?: string
  /** The predefined device configurations of the board definition; missing if there are none */
  DeviceConfigs?: DeviceConfigFile[]
  /** Whether the firmware starts with one of its device configurations instead of an empty one */
  UsesBundledDeviceConfig?: boolean
}

export type BoardPartnerLevel = "Core" | "Partner" | "Community"

/** The project of a partner or community board definition */
export type Community = {
  /** The project's name, e.g. "CoreFlightTech" */
  Project: string
  Website?: string
  Docs?: string
  Support?: string
}

/** A predefined device configuration of a board definition, e.g. for the prototyping board */
export type DeviceConfigFile = {
  Name: string
  Description?: string
  /** The file as the board definition lists it, e.g. "prototyping-board.mega.mfmc" */
  File: string
  /** Whether the install drawer shows it right away; if false, it's under "More configurations" */
  Featured: boolean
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
