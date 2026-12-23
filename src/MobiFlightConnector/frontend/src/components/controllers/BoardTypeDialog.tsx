import ConfirmationDialog from "@/components/ConfirmationDialog"
import { useTranslation } from "react-i18next"

type BoardTypeDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  /** The board type in the file; old files have none */
  fileBoardType?: string
  /** The board type of the controller */
  boardType?: string
  onConfirm: () => void
}

/** Asks whether to open a device configuration that was made for another board type */
const BoardTypeDialog = ({
  open,
  onOpenChange,
  fileBoardType,
  boardType,
  onConfirm,
}: BoardTypeDialogProps) => {
  const { t } = useTranslation("controller-management")
  const text = "ControllerManagement.DeviceConfiguration.BoardTypeWarning"

  return (
    <ConfirmationDialog
      open={open}
      onOpenChange={onOpenChange}
      title={t(`${text}.Title`)}
      description={
        fileBoardType
          ? t(`${text}.OtherType`, { fileBoardType, boardType })
          : t(`${text}.NoType`)
      }
      keepEditingLabel={t(`${text}.Keep`)}
      keepEditing={() => onOpenChange(false)}
      discardChangesLabel={t(`${text}.OpenAnyway`)}
      discardChanges={() => {
        onOpenChange(false)
        onConfirm()
      }}
    />
  )
}

export default BoardTypeDialog
