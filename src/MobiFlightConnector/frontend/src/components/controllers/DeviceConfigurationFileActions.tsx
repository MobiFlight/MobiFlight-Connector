import ConfirmationDialog from "@/components/ConfirmationDialog"
import BoardTypeDialog from "@/components/controllers/BoardTypeDialog"
import { Button } from "@/components/ui/button"
import {
  openDeviceConfiguration,
  saveDeviceConfiguration,
} from "@/lib/controller"
import { useAppMessage } from "@/lib/hooks/appMessage"
import {
  Controller,
  DeviceConfiguration,
  FirmwareDevice,
} from "@/types/controller"
import { DeviceConfigurationOpened } from "@/types/messages"
import { IconFileExport, IconFileImport } from "@tabler/icons-react"
import { useState } from "react"
import { useTranslation } from "react-i18next"

type DeviceConfigurationFileActionsProps = {
  controller: Controller
  /** The devices to save, with the changes that aren't uploaded yet */
  devices: FirmwareDevice[]
  /** Whether opening a file would replace changes that aren't uploaded yet */
  hasChanges: boolean
  isJobRunning: boolean
  /** Why no file can be opened; undefined if one can */
  readOnlyReason?: string
  onOpen: (devices: FirmwareDevice[]) => void
}

/** Opens a device configuration from a file and saves the current one to a file */
const DeviceConfigurationFileActions = ({
  controller,
  devices,
  hasChanges,
  isJobRunning,
  readOnlyReason,
  onOpen,
}: DeviceConfigurationFileActionsProps) => {
  const { t } = useTranslation("controller-management")
  const boardType = controller.DeviceConfiguration?.ModuleType
  const [isDiscardDialogOpen, setIsDiscardDialogOpen] = useState(false)
  const [isBoardTypeDialogOpen, setIsBoardTypeDialogOpen] = useState(false)
  // The file that is made for another board type, until the user decides whether to open it
  const [otherBoardFile, setOtherBoardFile] = useState<DeviceConfiguration>()

  const openFile = () => openDeviceConfiguration(controller.Serial)

  const handleOpenClick = () => {
    if (hasChanges) setIsDiscardDialogOpen(true)
    else openFile()
  }

  useAppMessage("DeviceConfigurationOpened", (message) => {
    const { Serial, DeviceConfiguration: file } =
      message.payload as DeviceConfigurationOpened
    if (Serial !== controller.Serial) return
    if (file.ModuleType === boardType) {
      onOpen(file.Items)
      return
    }
    setOtherBoardFile(file)
    setIsBoardTypeDialogOpen(true)
  })

  return (
    <>
      <span title={readOnlyReason}>
        <Button
          variant="ghost"
          size="sm"
          disabled={!!readOnlyReason}
          onClick={handleOpenClick}
        >
          <IconFileImport />
          {t("ControllerManagement.DeviceConfiguration.OpenFile")}
        </Button>
      </span>
      <Button
        variant="ghost"
        size="sm"
        disabled={isJobRunning}
        onClick={() => saveDeviceConfiguration(controller.Serial, devices)}
      >
        <IconFileExport />
        {t("ControllerManagement.DeviceConfiguration.SaveToFile")}
      </Button>
      <ConfirmationDialog
        open={isDiscardDialogOpen}
        onOpenChange={setIsDiscardDialogOpen}
        discardChanges={() => {
          setIsDiscardDialogOpen(false)
          // the changes stay until the user has chosen a file
          openFile()
        }}
        keepEditing={() => setIsDiscardDialogOpen(false)}
      />
      <BoardTypeDialog
        open={isBoardTypeDialogOpen}
        onOpenChange={setIsBoardTypeDialogOpen}
        fileBoardType={otherBoardFile?.ModuleType}
        boardType={boardType}
        onConfirm={() => otherBoardFile && onOpen(otherBoardFile.Items)}
      />
    </>
  )
}

export default DeviceConfigurationFileActions
