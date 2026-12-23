import Settings from "./settings"
import { FirmwareDevice } from "./controller"

// FrontendMessages are messages
// that are sent from the frontend to the backend
export type CommandMessageKey =
  | "ConfigEdit"
  | "CommandConfigContextMenu"
  | "CommandFileContextMenu"
  | "CommandConfigBulkAction"
  | "CommandUpdateConfigItem"
  | "CommandAddConfigItem"
  | "CommandResortConfigItem"
  | "CommandAddConfigFile"
  | "CommandMainMenu"
  | "CommandProjectToolbar"
  | "CommandDiscardChanges"
  | "CommandOpenLinkInBrowser"
  | "CommandControllerBindingsUpdate"
  | "CommandUserAuthentication"
  | "CommandFrontendState"
  | "CommandScanForInput"
  | "CommandRefreshPresets"
  | "CommandShutdown"
  | "CommandUpdateSettings"
  | "CommandUpdateControllerSettings"
  | "CommandControllerAction"
  | "CommandUndoConfigList"
  | "CommandStepperCalibration"
  | "CommandLcdDisplayPreview"
  | "CommandWatchController"
  | "CommandRemoveController"

export type CommandMessage =
  | CommandConfigContextMenu
  | CommandFileContextMenu
  | CommandConfigBulkAction
  | CommandUpdateConfigItem
  | CommandAddConfigItem
  | CommandResortConfigItem
  | CommandActiveConfigFile
  | CommandAddConfigFile
  | CommandMainMenu
  | CommandProjectToolbar
  | CommandDiscardChanges
  | CommandOpenLinkInBrowser
  | CommandControllerBindingsUpdate
  | CommandUserAuthentication
  | CommandFrontendState
  | CommandScanForInput
  | CommandRefreshPresets
  | CommandShutdown
  | CommandUpdateSettings
  | CommandUpdateControllerSettings
  | CommandControllerAction
  | CommandUndoConfigList
  | CommandStepperCalibration
  | CommandLcdDisplayPreview
  | CommandWatchController
  | CommandRemoveController

export interface CommandMessageBase {
  key: CommandMessageKey
}

// EditConfigMessage
// is sent to the backend
// when a config item shall be edited
export interface CommandConfigContextMenu extends CommandMessageBase {
  key: "CommandConfigContextMenu"
  payload: {
    action: "delete" | "duplicate" | "test" | "testStart" | "testStop"
    item: IConfigItem
  }
}

// EditConfigMessage
// is sent to the backend
// when a config item shall be edited
export interface CommandConfigBulkAction extends CommandMessageBase {
  key: "CommandConfigBulkAction"
  payload: {
    action: "delete" | "toggle"
    items: IConfigItem[]
  }
}

// CommandUpdateConfigItem
// Update basic properties of a config item
// Active, Name
export interface CommandUpdateConfigItem extends CommandMessageBase {
  key: "CommandUpdateConfigItem"
  payload: {
    item: IConfigItem
    change?: "rename" | "toggle"
  }
}

// CommandUpdateConfigItem
// Update basic properties of a config item
// Active, Name
export interface CommandAddConfigItem extends CommandMessageBase {
  key: "CommandAddConfigItem"
  payload: {
    name: string
    type: ConfigItemType
    // GUID of the config the new config is inserted after,
    // it is added at the end of the list if not set
    insertAfterGuid?: string
  }
}

export interface CommandResortConfigItem extends CommandMessageBase {
  key: "CommandResortConfigItem"
  payload: {
    items: IConfigItem[]
    newIndex: number
    sourceFileIndex?: number
    targetFileIndex?: number
  }
}

export interface CommandActiveConfigFile extends CommandMessageBase {
  key: "CommandActiveConfigFile"
  payload: {
    index: number
  }
}

// CommandAddConfigFile
// Add a new or existing config file to the project
export interface CommandAddConfigFile extends CommandMessageBase {
  key: "CommandAddConfigFile"
  payload: {
    type: "create" | "merge"
    label?: string
  }
}

// EditConfigMessage
// is sent to the backend
// when a config item shall be edited
export interface CommandFileContextMenu extends CommandMessageBase {
  key: "CommandFileContextMenu"
  payload: {
    action: "rename" | "remove" | "export" | "moveLeft" | "moveRight" | "move"
    index: number
    file: ConfigFile
    // used by "move"
    targetIndex?: number
  }
}

export interface CommandShutdown extends CommandMessageBase {
  key: "CommandShutdown"
  payload: {
    action: "discardChanges" | "saveChanges"
  }
}

export type CommandMainMenuPayload = {
  action:
    | "file.new"
    | "file.open"
    | "file.save"
    | "file.saveas"
    | "file.exit"
    | "file.recent"
    | "file.reload"
    | "project.edit"
    | "extras.hubhop.download"
    | "extras.msfs.reinstall"
    | "extras.copylogs"
    | "extras.serials"
    | "extras.settings"
    | "view.zoom.in"
    | "view.zoom.out"
    | "view.zoom.reset"
    | "view.log.toggle"
    | "help.docs"
    | "help.checkforupdate"
    | "help.discord"
    | "help.youtube"
    | "help.hubhop"
    | "help.about"
    | "help.releasenotes"
    | "help.donate"
    // virtual menu actions
    | "virtual.recent.remove"
  index?: number
  options?: {
    project?: ProjectInfo
    filePath?: string
    /** The controller to select in the classic controller settings ("extras.serials") */
    serial?: string
  }
}

export interface CommandMainMenu extends CommandMessageBase {
  key: "CommandMainMenu"
  payload: CommandMainMenuPayload
}

export type CommandProjectToolbarPayload = {
  action: "run" | "test" | "stop" | "toggleAutoRun" | "rename"
  value?: string
}

export interface CommandProjectToolbar extends CommandMessageBase {
  key: "CommandProjectToolbar"
  payload: CommandProjectToolbarPayload
}

export interface CommandDiscardChanges extends CommandMessageBase {
  key: "CommandDiscardChanges"
  payload: {
    project: Project
  }
}

export interface CommandOpenLinkInBrowser extends CommandMessageBase {
  key: "CommandOpenLinkInBrowser"
  payload: {
    url: string
  }
}

export interface CommandControllerBindingsUpdate extends CommandMessageBase {
  key: "CommandControllerBindingsUpdate"
  payload: {
    bindings: ControllerBinding[]
  }
}

export interface CommandUserAuthentication extends CommandMessageBase {
  key: "CommandUserAuthentication"
  payload: {
    flow: "login" | "logout"
    state: "started" | "success" | "cancelled" | "error"
    url?: string
  }
}

export interface CommandFrontendState extends CommandMessageBase {
  key: "CommandFrontendState"
  payload: {
    route: string
    state: "ready" | "loading" | "error"
    message?: string
  }
}

export interface CommandScanForInput extends CommandMessageBase {
  key: "CommandScanForInput"
  payload: {
    isScanning: boolean
  }
}

export interface CommandRefreshPresets extends CommandMessageBase {
  key: "CommandRefreshPresets"
  payload: {
    type: "prosim" | "vjoy"
  }
}

export interface CommandUpdateSettings extends CommandMessageBase {
  key: "CommandUpdateSettings"
  payload: {
    Settings: Partial<Settings>
  }
}

export interface CommandUpdateControllerSettings extends CommandMessageBase {
  key: "CommandUpdateControllerSettings"
  payload: {
    Serial: string
    Enabled: boolean
  }
}

// an action on a single controller, identified by its serial
export interface CommandControllerAction extends CommandMessageBase {
  key: "CommandControllerAction"
  payload:
    | {
        action:
          | "updateFirmware"
          | "removeFirmware"
          | "retryFirmwareJob"
          | "openDeviceConfiguration"
        serial: string
      }
    | {
        action: "installFirmware"
        serial: string
        /** The MobiFlight type of the firmware to install, e.g. "MobiFlight Mega" */
        mobiFlightType: string
        /**
         * The device configuration to upload after the firmware, as the board definition lists it;
         * missing to build your own
         */
        deviceConfig?: string
      }
    | {
        action: "uploadDeviceConfiguration" | "saveDeviceConfiguration"
        serial: string
        /** All devices of the device configuration, not only the changed ones */
        devices: FirmwareDevice[]
      }
}

export interface CommandStepperCalibration extends CommandMessageBase {
  key: "CommandStepperCalibration"
  payload: {
    controller: Partial<Controller>
    stepper: Partial<StepperConfig>
    action: "move" | "home"
    steps?: number
  }
}

export interface CommandUndoConfigList extends CommandMessageBase {
  key: "CommandUndoConfigList"
  payload: {
    steps?: number
  }
}

// CommandLcdDisplayPreview
// is sent to the backend with the current draft of an LCD config item
// the backend answers with an LcdDisplayPreview message
export interface CommandLcdDisplayPreview extends CommandMessageBase {
  key: "CommandLcdDisplayPreview"
  payload: {
    item: IConfigItem
  }
}

// CommandWatchController
// is sent by the controller details: the backend sends the input events
// of this controller as InputEvent messages; an empty serial stops it
export interface CommandWatchController extends CommandMessageBase {
  key: "CommandWatchController"
  payload: {
    serial: string
  }
}

// CommandRemoveController
// forgets a controller that is not available anymore, with its name and settings
export interface CommandRemoveController extends CommandMessageBase {
  key: "CommandRemoveController"
  payload: {
    Serial: string
  }
}
