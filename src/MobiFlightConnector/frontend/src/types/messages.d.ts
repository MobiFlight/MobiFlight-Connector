import { Settings } from "http2"
import { IConfigItem, IConfigValueOnlyItem, MobiFlightVariable } from "./config"
import { JoystickDefinition, MidiControllerDefinition } from "./definitions"
import { ProjectInfo } from "@/types/project"
import {
  Controller,
  ControllerBinding,
  DeviceConfiguration,
  DeviceReference,
} from "@/types/controller"
import { FirmwareJobStep, vJoyDefinition } from "@/types/controller"

export type AppMessageKey =
  | "StatusBarUpdate"
  | "ConfigFile"
  | "Project"
  | "RecentProjects"
  | "ConfigValueFullUpdate"
  | "ConfigValuePartialUpdate"
  | "ConfigValueRawAndFinalUpdate"
  | "Settings"
  | "ExecutionState"
  | "BoardDefinitions"
  | "JoystickDefinitions"
  | "MidiControllerDefinitions"
  | "ProjectStatus"
  | "OverlayState"
  | "Notification"
  | "HubHopState"
  | "ConnectedControllers"
  | "FirmwareJobFinished"
  | "DeviceConfigurationOpened"
  | "AuthenticationStatus"
  | "ControllerBindingsUpdate"
  | "ScanForInputResult"
  | "MobiFlightVariablesUpdate"
  | "ProSimDataRefDefinitionUpdate"
  | "VJoyDefinitionsUpdate"
  | "LogEntry"
  | "ShutdownConfirmationRequested"
  | "GoldSponsorsUpdate"
  | "ConfigListUndoState"
  | "ProfileMoveUndone"
  | "LcdDisplayPreview"
  | "InputEvent"

export type AppMessagePayload =
  | StatusBarUpdate
  | ConfigLoadedEvent
  | ConfigValueFullUpdate
  | ConfigValuePartialUpdate
  | ConfigValueRawAndFinalUpdate
  | ExecutionState
  | BoardDefinitions
  | JoystickDefinitions
  | MidiControllerDefinitions
  | ProjectStatus
  | OverlayState
  | Notification
  | HubHopState
  | RecentProjects
  | ConnectedControllers
  | FirmwareJobFinished
  | DeviceConfigurationOpened
  | AuthenticationStatus
  | ControllerBindingsUpdate
  | ScanForInputResult
  | ProSimDataRefDefinitionUpdate
  | VJoyDefinitionsUpdate
  | LogEntry
  | ShutdownConfirmationRequested
  | GoldSponsorsUpdate
  | ConfigListUndoState
  | ProfileMoveUndone
  | LcdDisplayPreview
  | InputEvent

// LcdDisplayPreview
// is sent from the backend as the answer to CommandLcdDisplayPreview
// the lines contain the text exactly as the LCD display shows it
export interface LcdDisplayPreview {
  GUID: string
  Lines: string[]
}

// AppMessage is the message format
// when receiving messages from the backend
export type AppMessage = {
  key: AppMessageKey
  payload: AppMessagePayload | Settings | Project
}

// ConfigLoadedEvent
// is sent from the backend
// when the config file was loaded
// the payload contains the config items
export interface ConfigLoadedEvent {
  FileName: string
  ConfigItems: IConfigItem[]
}

// StatusBarUpdate
// the status bar shall be updated
// with a new text and value
// this happens during startup
export interface StatusBarUpdate {
  Text: string
  Value: number
}

export interface ConfigValueFullUpdate {
  ConfigIndex: number
  ConfigItems: IConfigItem[]
}

export interface ConfigValuePartialUpdate {
  ConfigItems: IConfigItem[]
}

export interface ConfigValueRawAndFinalUpdate {
  ConfigItems: IConfigValueOnlyItem[]
}

export interface ExecutionState {
  IsRunning: boolean
  IsTesting: boolean
  RunAvailable: boolean
  TestAvailable: boolean
}

export interface BoardDefinitions {
  Definitions: BoardDefinition[]
}

export interface JoystickDefinitions {
  Definitions: JoystickDefinition[]
}

export interface MidiControllerDefinitions {
  Definitions: MidiControllerDefinition[]
}

export interface ProjectStatus {
  HasChanged: boolean
  SaveStatus: "idle" | "saving" | "success" | "error"
}

export interface OverlayState {
  Visible: boolean
}

export interface Notification {
  Event:
    | "ControllerAutoBindSuccessful"
    | "ControllerManualBindRequired"
    | "FirmwareUpdateAvailable"
    | "NewControllerFound"
    | "ProjectFileExtensionMigrated"
    | "SimConnectionLost"
    | "SimStopped"
    | "TestModeException"
    | "ProjectFileLoadError"
    | "ConfigListUndoFailed"
    | "DeviceConfigurationSaved"
    | "DeviceConfigurationSaveFailed"
    | "DeviceConfigurationOpenFailed"
  Guid?: string
  Context: Record<string, string> | null
}

export interface HubHopState {
  LastUpdate: Date | null
  ShouldUpdate: boolean
  UpdateProgress: number
  Result: "Success" | "Error" | "InProgress" | "Pending"
}

export interface RecentProjects {
  Projects: ProjectInfo[]
}

export interface ConnectedControllers {
  Controllers: Controller[]
}

// FirmwareJobFinished
// is sent when a firmware job succeeded:
// installing the firmware gives the controller a serial, removing it turns it back into a port, updating keeps it
export interface FirmwareJobFinished {
  /** The serial the job ran for, e.g. "PORT-COM5" */
  Serial: string
  /** The serial of the controller after the job, e.g. "SN-1a2-b3c" or "PORT-COM5", the same as Serial after an update */
  ControllerSerial: string
  /** The last step of the job, "UploadDeviceConfiguration" after uploading a device configuration */
  Step: FirmwareJobStep
}

// DeviceConfigurationOpened
// is sent when the user opened a file with a device configuration, as the answer to openDeviceConfiguration
export interface DeviceConfigurationOpened {
  /** The serial of the controller the file was opened for */
  Serial: string
  DeviceConfiguration: DeviceConfiguration
}

export interface AuthenticationStatus {
  Authenticated: boolean
}

export interface ConfigListUndoState {
  CanUndo: boolean
  History: string[]
  HistoryStart: number
}

export interface ProfileMoveUndone {
  FromIndex: number
  ToIndex: number
}

export type ShutdownConfirmationRequested = Record<string, never>

export type ControllerBindingsUpdate = {
  Bindings: ControllerBinding[]
}

export type ScanForInputResult = {
  Controller: Controller
  Device: DeviceReference
}

export type MobiFlightVariablesUpdate = {
  Variables: MobiFlightVariable[]
}

export type ProSimDataRefDefinitionUpdate = {
  DataRefs: Record<string, ProSimDataRefDefinition>
}

export type VJoyDefinitionsUpdate = {
  Definitions: vJoyDefinition[]
}

// Not sure what this is for
// but we are using it in the tests
// for mocking the chrome API
export type Message = AppMessagePayload

// InputEvent
// is sent from the backend for every input event
// of the controller set with CommandWatchController
export interface InputEvent {
  Serial: string
  DeviceName: string
  InputType: string
  /** The event of a button or encoder, e.g. PRESS or LEFT_FAST */
  Event: string | null
  /** The raw value; the position of an analog input or axis */
  Value: number
}
