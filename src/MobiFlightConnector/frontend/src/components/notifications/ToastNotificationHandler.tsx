import { useAppMessage } from "@/lib/hooks/appMessage"
import messageExchange from "@/lib/messageExchange"
import { Notification } from "@/types/messages"
import { toast } from "@/components/ui/ToastWrapper"
import { CommandMainMenu } from "@/types/commands"
import HubHopUpdateToast from "./HubHopUpdateToast"
import { useTranslation } from "react-i18next"
import { getConfigListHistoryTranslationKey } from "@/lib/configListHistory"
import { useLocation, useNavigate } from "react-router"

export const ToastNotificationHandler = () => {
  const { publish } = messageExchange
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { pathname } = useLocation()

  useAppMessage("Notification", (message) => {
    const notification = message.payload as Notification

    // The controller management shows new controllers and firmware updates itself
    const isControllerNotification =
      notification.Event === "NewControllerFound" ||
      notification.Event === "FirmwareUpdateAvailable"
    const isOnControllerManagement = pathname.startsWith("/controllers")
    if (isControllerNotification && isOnControllerManagement) return

    switch (notification.Event) {
      case "ControllerAutoBindSuccessful": {
        const controllerName =
          notification?.Context?.Controllers ?? "Unknown Controller"
        toast({
          id: "autobind-controllers-successful",
          title: t("Notifications.ControllerAutoBindSuccessful.Title"),
          description: t(
            "Notifications.ControllerAutoBindSuccessful.Description",
            { controllerName },
          ),
        })
        break
      }

      case "ControllerManualBindRequired": {
        const controllerName =
          notification?.Context?.Controllers ?? "Unknown Controller"
        toast({
          id: "manual-binding-required",
          title: t("Notifications.ControllerManualBindRequired.Title"),
          description: t(
            "Notifications.ControllerManualBindRequired.Description",
            { controllerName },
          ),
          button: {
            label: t("Notifications.ControllerManualBindRequired.Action"),
            onClick: () => {
              publish({
                key: "CommandMainMenu",
                payload: { action: "extras.serials" },
              } as CommandMainMenu)
            },
          },
        })
        break
      }

      case "FirmwareUpdateAvailable": {
        const count = Number(notification.Context?.Count ?? 0)
        toast({
          id: "firmware-update-available",
          title: t("Notifications.FirmwareUpdateAvailable.Title"),
          description: t("Notifications.FirmwareUpdateAvailable.Description", {
            count,
          }),
          button: {
            label: t("Notifications.FirmwareUpdateAvailable.Action"),
            onClick: () => navigate("/controllers"),
          },
          // a click on the toast hides it
          onCancel: () => {},
          // a newer count replaces it
          options: { id: "firmware-update-available" },
        })
        break
      }

      case "NewControllerFound": {
        const { Name, Port, Serial } = notification.Context ?? {}
        toast({
          id: `new-controller-${Serial}`,
          title: t("Notifications.NewControllerFound.Title"),
          description: t("Notifications.NewControllerFound.Description", {
            name: Name,
            port: Port,
          }),
          button: {
            label: t("Notifications.NewControllerFound.Action"),
            onClick: () => navigate(`/controllers/${Serial}`),
          },
          // a click on the toast hides it
          onCancel: () => {},
          // one per board
          options: { id: `new-controller-${Serial}` },
        })
        break
      }

      case "ProjectFileExtensionMigrated":
        toast({
          id: "file-extension-migrated",
          title: "Your project just got better!",
          description: `We have automatically migrated your project to use the new "Project" extension. You don't have to do anything. All safe and sound!`,
        })
        break

      case "SimConnectionLost": {
        const simType = notification?.Context?.SimType ?? "the simulator"
        toast({
          id: "sim-connection-lost",
          title: t("Notifications.SimConnectionLost.Title"),
          description: t("Notifications.SimConnectionLost.Description", {
            simType,
          }),
        })
        break
      }

      case "SimStopped":
        toast({
          id: "sim-stopped",
          title: t("Notifications.SimStopped.Title"),
          description: t("Notifications.SimStopped.Description"),
        })
        break

      case "TestModeException": {
        const errorMessage =
          notification?.Context?.ErrorMessage ?? "An error occurred"
        toast({
          id: "test-mode-exception",
          title: t("Notifications.TestModeException.Title"),
          description: t("Notifications.TestModeException.Description", {
            errorMessage,
          }),
        })
        break
      }

      case "ProjectFileLoadError": {
        const errorMessage =
          notification?.Context?.ErrorMessage ??
          "An error occurred while loading the project file."
        const fileName = notification?.Context?.FileName ?? "<<Unknown file>>"
        toast({
          id: "project-file-load-error",
          title: t("Notifications.ProjectFileLoadError.Title"),
          description: t("Notifications.ProjectFileLoadError.Description", {
            fileName,
            errorMessage,
          }),
        })
        break
      }

      case "ConfigListUndoFailed": {
        const actionType = notification.Context?.Action

        const action = actionType
          ? t(getConfigListHistoryTranslationKey(actionType), {
              defaultValue: actionType,
            })
          : t("Notifications.ConfigListUndoFailed.UnknownAction")

        toast({
          id: "config-list-undo-failed",
          title: t("Notifications.ConfigListUndoFailed.Title"),
          description: t("Notifications.ConfigListUndoFailed.Description", {
            action,
          }),
        })

        break
      }

      case "DeviceConfigurationSaved":
        toast({
          id: "device-configuration-saved",
          title: t(
            "ControllerManagement.DeviceConfiguration.Notifications.Saved.Title",
            { ns: "controller-management" },
          ),
          description: t(
            "ControllerManagement.DeviceConfiguration.Notifications.Saved.Description",
            {
              ns: "controller-management",
              fileName: notification.Context?.FileName,
            },
          ),
        })
        break

      case "DeviceConfigurationSaveFailed":
        toast({
          id: "device-configuration-save-failed",
          title: t(
            "ControllerManagement.DeviceConfiguration.Notifications.SaveFailed.Title",
            { ns: "controller-management" },
          ),
          description: t(
            "ControllerManagement.DeviceConfiguration.Notifications.SaveFailed.Description",
            {
              ns: "controller-management",
              fileName: notification.Context?.FileName,
              errorMessage: notification.Context?.ErrorMessage,
            },
          ),
        })
        break

      case "DeviceConfigurationOpenFailed":
        toast({
          id: "device-configuration-open-failed",
          title: t(
            "ControllerManagement.DeviceConfiguration.Notifications.OpenFailed.Title",
            { ns: "controller-management" },
          ),
          description: t(
            "ControllerManagement.DeviceConfiguration.Notifications.OpenFailed.Description",
            {
              ns: "controller-management",
              fileName: notification.Context?.FileName,
              errorMessage: notification.Context?.ErrorMessage,
            },
          ),
        })
        break

      default:
        console.error("Unhandled notification event:", notification.Event)
        break
    }
  })

  useAppMessage("HubHopState", (message) => {
    const status = message.payload
    if (
      status.ShouldUpdate &&
      status.Result === "Pending" &&
      status.UpdateProgress === 0
    ) {
      toast({
        id: "hubhop-auto-update",
        title: t("General.HubHopUpdate.Title"),
        description: t("General.HubHopUpdate.Description", { days: 7 }),
        button: {
          label: "Update Now",
          onClick: () => {
            publish({
              key: "CommandMainMenu",
              payload: { action: "extras.hubhop.download" },
            } as CommandMainMenu)
          },
        },
        // The toast uses onCancel to enable the built-in click-to-dismiss behavior.
        // No cancellation action is needed here; the toast wrapper handles dismissal.
        onCancel: () => {},
      })
    }

    if (status.Result === "InProgress" && status.UpdateProgress === 0) {
      toast({
        id: "hubhop-auto-update",
        title: t("General.HubHopUpdate.Title.Downloading"),
        description: <HubHopUpdateToast timeout={2000} />,
        options: {
          duration: Infinity, // Keep it open until completed
        },
      })
    }
  })

  // This component doesn't render anything visible
  return null
}
