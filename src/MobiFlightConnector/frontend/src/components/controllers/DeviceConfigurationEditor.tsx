import ConfirmationDialog from "@/components/ConfirmationDialog"
import AddDeviceDrawer from "@/components/controllers/AddDeviceDrawer"
import BoardTypeDialog from "@/components/controllers/BoardTypeDialog"
import DeviceConfigurationStatus from "@/components/controllers/DeviceConfigurationStatus"
import DeviceForm from "@/components/controllers/DeviceForm"
import DeviceList from "@/components/controllers/DeviceList"
import DeviceTestPanel from "@/components/controllers/DeviceTestPanel"
import ErrorFallback from "@/components/ErrorFallback"
import SplitViewLayout from "@/components/SplitViewLayout"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import {
  openDeviceConfiguration,
  saveDeviceConfiguration,
  uploadDeviceConfiguration,
} from "@/lib/controller"
import {
  createCustomDevice,
  createDevice,
  getNameProblem,
  replaceDevice,
} from "@/lib/deviceConfiguration"
import { useAppMessage } from "@/lib/hooks/appMessage"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { useInputEvents } from "@/lib/hooks/useInputEvents"
import { useControllerStore } from "@/stores/controllerStore"
import { DeviceConfiguration, FirmwareDevice } from "@/types/controller"
import {
  DeviceConfigurationOpened,
  FirmwareJobFinished,
} from "@/types/messages"
import {
  IconChevronLeft,
  IconFileExport,
  IconFileImport,
  IconPlus,
} from "@tabler/icons-react"
import { isEqual } from "lodash-es"
import { useState } from "react"
import { ErrorBoundary } from "react-error-boundary"
import { useTranslation } from "react-i18next"
import { useNavigate, useParams } from "react-router"

/** Shows the device configuration of the controller in the route */
const DeviceConfigurationEditor = () => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-configuration-editor")
  const navigate = useNavigate()
  const { serial, device: deviceParam } = useParams()
  const controller = useControllerStore((state) =>
    state.allControllers.find((c) => c.Serial === serial),
  )
  const controllerRoute = `/controllers/${encodeURIComponent(serial ?? "")}`
  const configRoute = `${controllerRoute}/config`
  const [filterText, setFilterText] = useState("")
  const [isAddDeviceOpen, setIsAddDeviceOpen] = useState(false)
  // What the user wants to do although there are changes that aren't uploaded yet
  const [actionToConfirm, setActionToConfirm] = useState<"leave" | "openFile">()

  const job = controller?.FirmwareJob
  const runningJob = job && !job.Failed ? job : undefined
  const isOutdated = !!controller?.Firmware?.UpdateAvailable

  // A firmware job disconnects the controller for a moment, and an update keeps the device configuration,
  // so the list stays while a job runs
  const [lastDeviceConfiguration, setLastDeviceConfiguration] = useState({
    serial,
    deviceConfiguration: controller?.DeviceConfiguration,
  })
  const hasNewDeviceConfiguration =
    !!controller?.DeviceConfiguration &&
    controller.DeviceConfiguration !==
      lastDeviceConfiguration.deviceConfiguration
  if (hasNewDeviceConfiguration) {
    setLastDeviceConfiguration({
      serial,
      deviceConfiguration: controller.DeviceConfiguration,
    })
  }
  const deviceConfiguration =
    controller?.DeviceConfiguration ??
    (runningJob && lastDeviceConfiguration.serial === serial
      ? lastDeviceConfiguration.deviceConfiguration
      : undefined)

  // The devices with the changes that aren't uploaded yet; undefined without changes
  const [draft, setDraft] = useState<FirmwareDevice[]>()
  const uploadedDevices = deviceConfiguration?.Items
  const devices = uploadedDevices && (draft ?? uploadedDevices)
  const hasChanges = !!draft && !isEqual(draft, uploadedDevices)

  useAppMessage("FirmwareJobFinished", (message) => {
    const { ControllerSerial, Step } = message.payload as FirmwareJobFinished
    if (ControllerSerial === serial && Step === "UploadDeviceConfiguration")
      setDraft(undefined)
  })

  // The route has the position of the selected device, because the name can change.
  // It can be too high for a moment, because the route changes a little later than the devices
  const selectedIndex =
    devices && deviceParam !== undefined
      ? Math.min(Number(deviceParam), devices.length - 1)
      : undefined
  // Going back opens the previous device
  const selectDevice = (index: number) =>
    navigate(`${configRoute}/${index}`, { replace: index === selectedIndex })
  // Going back skips a device that the user didn't select
  const showDevice = (index: number) =>
    navigate(`${configRoute}/${index}`, { replace: true })
  const closeDevice = () => navigate(configRoute)

  const selectedDevice =
    selectedIndex === undefined ? undefined : devices?.[selectedIndex]
  const [showNameProblems, setShowNameProblems] = useState(false)

  const readOnlyReason = runningJob
    ? t("ControllerManagement.DeviceConfiguration.ReadOnly.FirmwareJob")
    : isOutdated
      ? t("ControllerManagement.DeviceConfiguration.ReadOnly.FirmwareOutdated")
      : undefined

  // The controller only knows the uploaded devices, so a new or renamed one gets no events yet
  const inputStates = useInputEvents(serial, true, true)

  const addDevice = (device: FirmwareDevice | undefined) => {
    if (!devices || !device) return
    setDraft([...devices, device])
    selectDevice(devices.length)
    // otherwise the filter could hide the new device
    setFilterText("")
  }

  const updateSelectedDevice = (updated: FirmwareDevice) => {
    if (!devices || selectedIndex === undefined) return
    setDraft(replaceDevice(devices, selectedIndex, updated))
  }

  const moveDevice = (from: number, to: number) => {
    if (!devices || from === to) return
    const moved = [...devices]
    moved.splice(to, 0, ...moved.splice(from, 1))
    setDraft(moved)
    showDevice(to)
  }

  const removeSelectedDevice = () => {
    if (!devices || selectedIndex === undefined) return
    const remaining = devices.filter((_, index) => index !== selectedIndex)
    setDraft(remaining)
    // selects the next device, or the one before if it was the last
    showDevice(Math.max(0, Math.min(selectedIndex, remaining.length - 1)))
  }

  const discardChanges = () => {
    setDraft(undefined)
    // a closed form stays closed
    if (selectedIndex !== undefined) showDevice(0)
    setShowNameProblems(false)
  }

  const leaveEditor = () => navigate(controllerRoute)

  const handleBackClick = () => {
    // changes that are being uploaded aren't lost
    if (hasChanges && !runningJob) {
      setActionToConfirm("leave")
      return
    }
    leaveEditor()
  }

  const openFile = () => {
    if (controller) openDeviceConfiguration(controller.Serial)
  }

  const handleOpenFileClick = () => {
    if (hasChanges) setActionToConfirm("openFile")
    else openFile()
  }

  const showOpenedFile = (file: DeviceConfiguration) => {
    setDraft(file.Items)
    setShowNameProblems(false)
    setFilterText("")
    showDevice(0)
  }

  // The file that is made for another board type, until the user decides whether to open it
  const [otherBoardFile, setOtherBoardFile] = useState<DeviceConfiguration>()
  const [isBoardTypeDialogOpen, setIsBoardTypeDialogOpen] = useState(false)

  useAppMessage("DeviceConfigurationOpened", (message) => {
    const { Serial, DeviceConfiguration: file } =
      message.payload as DeviceConfigurationOpened
    if (Serial !== serial) return
    if (file.ModuleType === deviceConfiguration?.ModuleType) {
      showOpenedFile(file)
      return
    }
    setOtherBoardFile(file)
    setIsBoardTypeDialogOpen(true)
  })

  const applyChanges = () => {
    if (!controller || !devices) return
    // stays on the selected device if its name has a problem, otherwise shows the first one that has
    const invalidDevice = [selectedDevice, ...devices].find(
      (device) => device && getNameProblem(device, devices),
    )
    setShowNameProblems(!!invalidDevice)
    if (invalidDevice) showDevice(devices.indexOf(invalidDevice))
    else uploadDeviceConfiguration(controller.Serial, devices)
  }

  const filterPlaceholder = t(
    "ControllerManagement.DeviceConfiguration.FilterPlaceholder",
  )

  return (
    <SplitViewLayout>
      <SplitViewLayout.Left>
        <Card
          className="flex min-h-0 grow flex-col overflow-hidden border-none shadow-none"
          data-testid="device-configuration-editor"
        >
          <CardHeader>
            <div className="flex flex-row flex-wrap items-start gap-2">
              <Button variant="ghost" size="icon" onClick={handleBackClick}>
                <IconChevronLeft />
                <span className="sr-only">{t("Dialog.General.GoBack")}</span>
              </Button>
              <div className="flex flex-col gap-2">
                <CardTitle>
                  <h2>{t("ControllerManagement.DeviceConfiguration.Title")}</h2>
                </CardTitle>
                <CardDescription>{controller?.Name ?? serial}</CardDescription>
              </div>
              {controller && (
                <div className="ml-auto flex flex-row items-center gap-2 self-center">
                  <DeviceConfigurationStatus controller={controller} />
                  {devices && (
                    <>
                      <span title={readOnlyReason}>
                        <Button
                          variant="ghost"
                          size="sm"
                          disabled={!!readOnlyReason}
                          onClick={handleOpenFileClick}
                        >
                          <IconFileImport />
                          {t(
                            "ControllerManagement.DeviceConfiguration.OpenFile",
                          )}
                        </Button>
                      </span>
                      <Button
                        variant="ghost"
                        size="sm"
                        disabled={!!runningJob}
                        onClick={() =>
                          saveDeviceConfiguration(controller.Serial, devices)
                        }
                      >
                        <IconFileExport />
                        {t(
                          "ControllerManagement.DeviceConfiguration.SaveToFile",
                        )}
                      </Button>
                    </>
                  )}
                </div>
              )}
            </div>
          </CardHeader>
          <CardContent className="flex min-h-0 grow flex-col gap-2">
            {!devices ? (
              <p className="text-muted-foreground">
                {t("ControllerManagement.Devices.Disconnected")}
              </p>
            ) : (
              <>
                <div className="flex flex-row flex-wrap items-center gap-2 pb-2">
                  <Input
                    className="h-8 w-48 md:w-64"
                    placeholder={filterPlaceholder}
                    aria-label={filterPlaceholder}
                    value={filterText}
                    disabled={devices.length === 0}
                    onChange={(e) => setFilterText(e.target.value)}
                  />
                  {devices.length > 0 && (
                    // A disabled button shows no tooltip itself
                    <span title={readOnlyReason}>
                      <Button
                        variant="outline"
                        size="sm"
                        className="h-8"
                        disabled={!!readOnlyReason}
                        onClick={() => setIsAddDeviceOpen(true)}
                      >
                        <IconPlus />
                        {t(
                          "ControllerManagement.DeviceConfiguration.AddDevice",
                        )}
                      </Button>
                    </span>
                  )}
                </div>
                {devices.length === 0 ? (
                  <Card>
                    <CardContent className="flex flex-col items-center gap-2 p-8 text-center">
                      <h3 className="text-lg font-semibold">
                        {t(
                          "ControllerManagement.DeviceConfiguration.Empty.Title",
                        )}
                      </h3>
                      <p className="text-muted-foreground max-w-md text-sm">
                        {t(
                          "ControllerManagement.DeviceConfiguration.Empty.Hint",
                        )}
                      </p>
                      <span title={readOnlyReason} className="mt-2">
                        <Button
                          size="sm"
                          disabled={!!readOnlyReason}
                          onClick={() => setIsAddDeviceOpen(true)}
                        >
                          <IconPlus />
                          {t(
                            "ControllerManagement.DeviceConfiguration.AddDevice",
                          )}
                        </Button>
                      </span>
                    </CardContent>
                  </Card>
                ) : (
                  <div className="flex min-h-0 grow flex-row items-start">
                    <DeviceList
                      serial={serial ?? ""}
                      devices={devices}
                      inputStates={inputStates}
                      definitions={controller?.CustomDeviceDefinitions}
                      filterText={filterText}
                      selectedIndex={selectedIndex}
                      onSelect={selectDevice}
                      onMove={moveDevice}
                      readOnly={!!readOnlyReason}
                    />
                  </div>
                )}
                {hasChanges && (
                  <div className="border-border mt-auto flex flex-row justify-end gap-2 border-t pt-4">
                    <Button
                      variant="outline"
                      disabled={!!readOnlyReason}
                      onClick={discardChanges}
                    >
                      {t("Dialog.General.DiscardChanges")}
                    </Button>
                    <Button disabled={!!readOnlyReason} onClick={applyChanges}>
                      {t("Dialog.General.ApplyChanges")}
                    </Button>
                  </div>
                )}
              </>
            )}
          </CardContent>
          <ConfirmationDialog
            open={!!actionToConfirm}
            onOpenChange={() => setActionToConfirm(undefined)}
            discardChanges={() => {
              setActionToConfirm(undefined)
              // the changes stay until the user has chosen a file
              if (actionToConfirm === "openFile") openFile()
              else leaveEditor()
            }}
            keepEditing={() => setActionToConfirm(undefined)}
          />
          <BoardTypeDialog
            open={isBoardTypeDialogOpen}
            onOpenChange={setIsBoardTypeDialogOpen}
            fileBoardType={otherBoardFile?.ModuleType}
            boardType={deviceConfiguration?.ModuleType}
            onConfirm={() => otherBoardFile && showOpenedFile(otherBoardFile)}
          />
          <ErrorBoundary FallbackComponent={ErrorFallback}>
            <AddDeviceDrawer
              open={isAddDeviceOpen}
              onOpenChange={setIsAddDeviceOpen}
              controller={controller}
              devices={devices ?? []}
              onAdd={(type) =>
                addDevice(createDevice(type, controller, devices ?? []))
              }
              onAddCustomDevice={(definition) =>
                addDevice(
                  createCustomDevice(definition, controller, devices ?? []),
                )
              }
            />
          </ErrorBoundary>
        </Card>
      </SplitViewLayout.Left>
      <SplitViewLayout.Right resetKey={selectedIndex}>
        {devices && selectedDevice && (
          <DeviceForm
            device={selectedDevice}
            devices={devices}
            pins={controller?.Pins ?? []}
            definitions={controller?.CustomDeviceDefinitions}
            readOnlyReason={readOnlyReason}
            showNameProblem={showNameProblems}
            onChange={updateSelectedDevice}
            onRemove={removeSelectedDevice}
            onClose={closeDevice}
          >
            {controller && (
              <ErrorBoundary
                key={selectedDevice.Name}
                FallbackComponent={ErrorFallback}
              >
                <DeviceTestPanel
                  controller={controller}
                  device={selectedDevice}
                  inputState={inputStates[selectedDevice.Name]}
                  hasChanges={hasChanges}
                  disabled={!!runningJob}
                  onApply={applyChanges}
                />
              </ErrorBoundary>
            )}
          </DeviceForm>
        )}
      </SplitViewLayout.Right>
    </SplitViewLayout>
  )
}

export default DeviceConfigurationEditor
