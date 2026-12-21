import { Button } from "@/components/ui/button"
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import { useTranslation } from "react-i18next"

export type ConfirmationDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  /** The red button */
  discardChanges: () => void
  keepEditing: () => void
  /** The texts default to the question about unsaved changes */
  title?: string
  description?: string
  keepEditingLabel?: string
  discardChangesLabel?: string
}

const ConfirmationDialog = ({
  open,
  onOpenChange,
  discardChanges,
  keepEditing,
  title,
  description,
  keepEditingLabel,
  discardChangesLabel,
}: ConfirmationDialogProps) => {
  const { t } = useTranslation()

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent>
        <DialogHeader className="">
          <DialogTitle>{title ?? t("Dialog.UnsavedChanges.Title")}</DialogTitle>
          <DialogDescription>
            {description ?? t("Dialog.UnsavedChanges.Description")}
          </DialogDescription>
        </DialogHeader>
        <div className="flex flex-row justify-end gap-4">
          <Button variant="outline" onClick={keepEditing}>
            {keepEditingLabel ?? t("Dialog.UnsavedChanges.KeepEditing")}
          </Button>
          <Button variant="destructive" onClick={discardChanges}>
            {discardChangesLabel ?? t("Dialog.General.DiscardChanges")}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  )
}
export default ConfirmationDialog
