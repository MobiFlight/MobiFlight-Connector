import { Controller } from "./controller"
import { ModifierList } from "./modifier"
import { InputDeviceType, OutputDeviceType } from "./controller"
import type { ConnectorValueType } from "./connectorValue"

// eslint-disable-next-line @typescript-eslint/no-unused-vars
export interface IDictionary<T, K extends string | number | symbol> {
  [Key in K]: T
}

export interface IConfigValueOnlyItem {
  GUID: string
  RawValue?: string | null
  Value?: string | null
  Status: IDictionary<string, ConfigItemStatusType>
}

export interface ConnectorValue {
  type: ConnectorValueType
  Float64: number
  String: string | null
}

export interface IConfigItem extends IConfigValueOnlyItem {
  Active: boolean
  Type: ConfigItemType
  // This is the name of the config item
  Name: string
  // name / serial of the device
  Controller?: Partial<Controller>
  Device?: IDeviceConfig | null
  // Tags: string[];
  Preconditions?: Precondition[]
  button?: ButtonTrigger
  inputMultiplexer?: ButtonTrigger
  inputShiftRegister?: ButtonTrigger
  encoder?: EncoderTrigger
  analog?: AnalogTrigger
  ConfigRefs?: ConfigReference[]
  Modifiers?: ModifierList
  // output configs only
  TestValue?: ConnectorValue
}

export type Source =
  | SimConnectSource
  | XplaneSource
  | VariableSource
  | FsuipcSource
  | ProSimSource
  | NvanSource
export type SourceType = Source["Type"]

export interface SimConnectSource {
  Type: "SimConnectSource"
  SimConnectValue: {
    UUID: uuid
    Value: string
  }
}

export interface XplaneSource {
  Type: "XplaneSource"
  XplaneDataRef: {
    Path: string
  }
}

export interface VariableSource {
  Type: "VariableSource"
  MobiFlightVariable: MobiFlightVariable
}

export interface ProSimSource {
  Type: "ProSimSource"
  ProSimDataRef: {
    Path: string
  }
}

export interface NvanSource {
  Type: "NvanSource"
  NvanDataRef: {
    Path: string
  }
}

export interface FsuipcSource {
  Type: "FsuipcSource"
  FSUIPC: FsuipcOffset
}

export type ConfigItemStatusType =
  | "Precondition"
  | "Source"
  | "Modifier"
  | "Test"
  | "Device"
  | "ConfigRef"

export interface IDictionary<T> {
  [Key: string]: T
}

export type ControllerType = "MobiFlight" | "Joystick" | "Midi" | "Unknown"

export type ConfigItemType = "InputConfigItem" | "OutputConfigItem"

export interface OutputConfigItem extends IConfigItem {
  Type: "OutputConfigItem"
  Source: Source
  ButtonInputConfig?: ButtonTrigger
  AnalogInputConfig?: AnalogTrigger
}

export interface InputConfigItem extends IConfigItem {
  Type: "InputConfigItem"
}

export interface IDeviceConfig {
  Type: InputDeviceType | OutputDeviceType
  Name: string
}

export interface OutputDeviceConfig extends IDeviceConfig {
  Type: OutputDeviceType
}

export interface ExtendedDeviceConfig extends IDeviceConfig {
  Pin?: string | null
  SubIndex?: number | null
}

export interface ConfigFile {
  Label: string
  FileName: string | null
  ConfigItems: IConfigItem[]
}

export interface Action {
  Type: string | null
}

export type ButtonHoldOptions = {
  HoldDelay: number
  RepeatDelay: number
}

export type ButtonLongReleaseOptions = {
  LongReleaseDelay: number
}

export type ButtonTrigger = {
  onPress?: Action
  onRelease?: Action
  onHold?: Action
  onLongRelease?: Action
}

export type ButtonTrigger = ButtonTrigger &
  Partial<ButtonHoldOptions> &
  Partial<ButtonLongReleaseOptions>

export interface EncoderTrigger {
  onLeft?: Action
  onRight?: Action
  onLeftFast?: Action
  onRightFast?: Action
}

export interface AnalogTrigger {
  onChange?: Action
}

export interface MsfsInputAction extends Action {
  Type: "MSFS2020CustomInputAction"
  Command: string
  PresetId: string
}

export interface XplaneInputAction extends Action {
  Type: "XplaneInputAction"
  InputType: "DataRef" | "Command" | null
  Path: string | null
  Expression: string
}

export interface MobiFlightVariableAction extends Action {
  Type: "VariableInputAction"
  Variable: MobiFlightVariable
}

export type MobiFlightVariableType = "number" | "string"
export interface MobiFlightVariable {
  TYPE: MobiFlightVariableType
  Name: string
  Number: number
  Text: string
  Expression: string
}

export interface VJoyInputAction extends Action {
  Type: "VJoyInputAction"
  vJoyID: number
  buttonNr: number
  axisString: string
  buttonComand: boolean
  sendValue: string
}

export interface RetriggerInputAction extends Action {
  Type: "RetriggerInputAction"
}

export interface ProSimInputAction extends Action {
  Type: "ProSimInputAction"
  Path: string
  Expression: string
}

export interface NvanInputAction extends Action {
  Type: "NvanInputAction"
  Path: string
  Expression: string
}

export interface EventIdInputAction extends Action {
  Type: "EventIdInputAction"
  EventId: string
  Param: string
}

export interface PmdgEventIdInputAction extends EventIdInputAction {
  Type: "PmdgEventIdInputAction"
  AircraftType: "B737" | "B747" | "B777"
}

export interface LuaMacroInputAction extends Action {
  Type: "LuaMacroInputAction"
  MacroName: string
  MacroValue: string
}

export interface KeyInputAction extends Action {
  Type: "KeyInputAction"
  Code: string
  Control: boolean
  Alt: boolean
  Shift: boolean
}

export interface JeehellInputAction extends EventIdInputAction {
  Type: "JeehellInputAction"
}

export type FsuipcOffset = {
  Offset: number
  Size: number
  Mask: number
  BcdMode: boolean
  OffsetType: 0 | 1 | 2 // 0 = Integer, 1 = Float, 2 = String
}

export interface FsuipcOffsetInputAction extends Action {
  Type: "FsuipcOffsetInputAction"
  FSUIPC: FsuipcOffset
  Value: string
  Modifiers: ModifierList
}

export type PreconditionType = "variable" | "pin" | "config"

export type Precondition = {
  Type: PreconditionType
  Ref: string
  Pin: string | null
  Operand: "=" | "<>" | "<" | ">" | "<=" | ">="
  Value: string
  Logic: "and" | "or"
  Active: boolean
}

export type ConfigReference = {
  Active: boolean
  Placeholder: string
  Ref: string
  TestValue: string
}

/* Output devices */
export interface OutputConfig extends OutputDeviceConfig {
  Type: "Output"
  Pin: string
  Brightness: number
  PwmMode: boolean
}

export interface ShiftRegisterConfig extends OutputDeviceConfig {
  Type: "ShiftRegister"
  Address: string
  Pin: string
}

export interface LedModuleConfig extends OutputDeviceConfig {
  Type: "LedModule"
  DisplayLedAddress: string
  DisplayLedModuleSize: number
  DisplayLedPadding: boolean
  DisplayLedPaddingChar: string
  DisplayLedDigits: string[]
  DisplayLedDecimalPoints: string[]
  DisplayLedReverseDigits: boolean
  DisplayLedBrightnessReference: string
}

export interface LcdDisplayConfig extends OutputDeviceConfig {
  Type: "LcdDisplay"
  Address: string
  Lines: string[]
}

export interface ServoConfig extends OutputDeviceConfig {
  Type: "Servo"
  Address: string
  Min: string
  Max: string
  MaxRotationPercent: string
}

export interface StepperConfig extends OutputDeviceConfig {
  Type: "Stepper"
  Address: string
  InputRev: number
  OutputRev: number
  TestValue: number
  CompassMode: boolean
  Acceleration: number
  Speed: number
}

export interface CustomDeviceConfig extends OutputDeviceConfig {
  Type: "CustomDevice"
  CustomType: string
  CustomName: string
  MessageType: number
  Value: string
}
