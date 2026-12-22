import AddDeviceDrawer from "@/components/controllers/AddDeviceDrawer"
import DeviceForm from "@/components/controllers/DeviceForm"
import FirmwareJobProgress from "@/components/controllers/FirmwareJobProgress"
import FirmwareJobSucceeded from "@/components/controllers/FirmwareJobSucceeded"
import ErrorFallback from "@/components/ErrorFallback"
import DeviceIcon from "@/components/icons/DeviceIcon"
import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import { Alert } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  formatI2CAddress,
  getDevicePins,
  updateFirmware,
} from "@/lib/controller"
import {
  AddableDeviceType,
  createDevice,
  EditedDevice,
  getDeviceChange,
  removeDevice,
} from "@/lib/deviceConfiguration"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import {
  SUCCEEDED_FIRMWARE_JOB_DURATION,
  useSucceededFirmwareJobs,
} from "@/lib/hooks/useSucceededFirmwareJobs"
import { useControllerStore } from "@/stores/controllerStore"
import { FirmwareDevice, FirmwareJobStep } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { IconChevronLeft, IconPlus } from "@tabler/icons-react"
import { useEffect, useState } from "react"
import { ErrorBoundary } from "react-error-boundary"
import { useTranslation } from "react-i18next"
import { useLocation, useNavigate, useParams } from "react-router"

/** Matches part of the name, or one of the pins exactly, so "2" doesn't find pin 22 */
const matchesFilter = (device: FirmwareDevice, filterText: string) => {
  const text = filterText.trim().toLowerCase()
  return (
    text === "" ||
    device.Name.toLowerCase().includes(text) ||
    getDevicePins(device).includes(text)
  )
}

/** Shows the device configuration of the controller in the route */
const DeviceConfigurationEditor = () => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("device-configuration-editor")
  const navigate = useNavigate()
  const { serial } = useParams()
  const controller = useControllerStore((state) =>
    state.allControllers.find((c) => c.Serial === serial),
  )
  const [filterText, setFilterText] = useState("")
  const [isAddDeviceOpen, setIsAddDeviceOpen] = useState(false)

  const succeededFirmwareJobs = useSucceededFirmwareJobs()

  const job = controller?.FirmwareJob
  const runningJob = job && !job.Failed ? job : undefined

  // An install finishes before this view opens, so its success comes with the navigation.
  // The browser keeps the state on reload and when going back, so it is cleared right away.
  const { pathname, state } = useLocation()
  const [installedStep, setInstalledStep] = useState(
    (state as { succeededStep?: FirmwareJobStep } | null)?.succeededStep,
  )
  useEffect(() => {
    if (!installedStep) return
    navigate(pathname, { replace: true, state: null })
    const timer = setTimeout(
      () => setInstalledStep(undefined),
      SUCCEEDED_FIRMWARE_JOB_DURATION,
    )
    return () => clearTimeout(timer)
  }, [installedStep, pathname, navigate])

  const succeededStep =
    installedStep ?? (serial ? succeededFirmwareJobs[serial] : undefined)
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
  const [draft, setDraft] = useState<EditedDevice[]>()
  const uploadedDevices = deviceConfiguration?.Items
  const editedDevices: EditedDevice[] | undefined =
    uploadedDevices &&
    (draft ?? uploadedDevices.map((device) => ({ device, original: device })))
  const devices = editedDevices
    ?.filter(({ isRemoved }) => !isRemoved)
    .map(({ device }) => device)
  const changeCount = editedDevices?.filter(getDeviceChange).length ?? 0

  // by position, because the name can change
  const [selectedIndex, setSelectedIndex] = useState(0)
  const selected = editedDevices?.[selectedIndex]
  const selectedDevice = selected?.isRemoved ? undefined : selected?.device

  const readOnlyReason = runningJob
    ? t("ControllerManagement.DeviceConfiguration.ReadOnly.FirmwareJob")
    : isOutdated
      ? t("ControllerManagement.DeviceConfiguration.ReadOnly.FirmwareOutdated")
      : undefined

  const addDevice = (type: AddableDeviceType) => {
    if (!editedDevices || !devices) return
    const device = createDevice(type, controller, devices)
    if (!device) return
    setDraft([...editedDevices, { device }])
    setSelectedIndex(editedDevices.length)
    // otherwise the filter could hide the new device
    setFilterText("")
  }

  const updateSelectedDevice = (device: FirmwareDevice) =>
    setDraft(
      editedDevices?.map((edited, index) =>
        index === selectedIndex ? { ...edited, device } : edited,
      ),
    )

  const removeSelectedDevice = () => {
    if (!editedDevices) return
    const remaining = removeDevice(editedDevices, selectedIndex)
    setDraft(remaining)
    // selects the next device, or the one before if it was the last
    const selectable = remaining.flatMap(({ isRemoved }, index) =>
      isRemoved ? [] : [index],
    )
    setSelectedIndex(
      selectable.find((index) => index >= selectedIndex) ??
        selectable[selectable.length - 1] ??
        0,
    )
  }

  const discardChanges = () => {
    setDraft(undefined)
    setSelectedIndex(0)
  }

  const filteredDevices = editedDevices
    ?.map((edited, index) => ({
      device: edited.device,
      change: getDeviceChange(edited),
      index,
    }))
    .filter(({ device }) => matchesFilter(device, filterText))
  const filterPlaceholder = t(
    "ControllerManagement.DeviceConfiguration.FilterPlaceholder",
  )
  const listLabel = t("ControllerManagement.Details.Devices")

  return (
    <Card
      className="flex min-h-0 grow flex-col border-none shadow-none"
      data-testid="device-configuration-editor"
    >
      <CardHeader>
        <div className="flex flex-row items-start gap-2">
          <Button
            variant="ghost"
            size="icon"
            onClick={() => navigate(`/controllers/${serial}`)}
          >
            <IconChevronLeft />
            <span className="sr-only">{t("Dialog.General.GoBack")}</span>
          </Button>
          <div className="flex flex-col gap-2">
            <CardTitle>
              <h2>{t("ControllerManagement.DeviceConfiguration.Title")}</h2>
            </CardTitle>
            <CardDescription>{controller?.Name ?? serial}</CardDescription>
          </div>
        </div>
      </CardHeader>
      <CardContent className="flex min-h-0 grow flex-col gap-2">
        {controller && (runningJob || succeededStep || isOutdated) && (
          <Alert
            role="status"
            className="flex flex-row flex-wrap items-center gap-x-4 gap-y-2 p-3"
          >
            {runningJob ? (
              <FirmwareJobProgress
                job={runningJob}
                label={controller.Name}
                className="w-72"
              />
            ) : succeededStep ? (
              <FirmwareJobSucceeded step={succeededStep} />
            ) : (
              <>
                <span className="text-sm">
                  {t(
                    "ControllerManagement.DeviceConfiguration.FirmwareOutdated",
                    { version: controller.Firmware?.Current },
                  )}
                </span>
                <Button
                  variant="secondary"
                  size="sm"
                  onClick={() => updateFirmware(controller.Serial)}
                >
                  <FirmwareActionIcon action="Update" />
                  {t("ControllerManagement.Details.UpdateFirmware")}
                </Button>
              </>
            )}
          </Alert>
        )}
        {!editedDevices ? (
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
                disabled={editedDevices.length === 0}
                onChange={(e) => setFilterText(e.target.value)}
              />
              {editedDevices.length > 0 && (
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
                    {t("ControllerManagement.DeviceConfiguration.AddDevice")}
                  </Button>
                </span>
              )}
            </div>
            {editedDevices.length === 0 ? (
              <Card>
                <CardContent className="flex flex-col items-center gap-2 p-8 text-center">
                  <h3 className="text-lg font-semibold">
                    {t("ControllerManagement.DeviceConfiguration.Empty.Title")}
                  </h3>
                  <p className="text-muted-foreground max-w-md text-sm">
                    {t("ControllerManagement.DeviceConfiguration.Empty.Hint")}
                  </p>
                  <span title={readOnlyReason} className="mt-2">
                    <Button
                      size="sm"
                      disabled={!!readOnlyReason}
                      onClick={() => setIsAddDeviceOpen(true)}
                    >
                      <IconPlus />
                      {t("ControllerManagement.DeviceConfiguration.AddDevice")}
                    </Button>
                  </span>
                </CardContent>
              </Card>
            ) : (
              <div className="flex min-h-0 grow flex-row items-start gap-6">
                {filteredDevices?.length === 0 ? (
                  <p className="text-muted-foreground grow">
                    {t("ControllerManagement.DeviceConfiguration.NoMatch")}
                  </p>
                ) : (
                  <ScrollArea className="h-full min-w-0 grow">
                    <ul
                      aria-label={listLabel}
                      className="border-border divide-border flex flex-col divide-y overflow-hidden rounded-md border"
                    >
                      {filteredDevices?.map(({ device, change, index }) => (
                        <li
                          key={index}
                          aria-current={
                            index === selectedIndex ? "true" : undefined
                          }
                          className="hover:bg-muted/40 aria-current:bg-primary/10"
                        >
                          <button
                            type="button"
                            disabled={change === "Removed"}
                            className="group focus-visible:bg-muted flex w-full cursor-pointer flex-row items-center gap-3 px-3 py-2 text-left outline-hidden disabled:pointer-events-none"
                            onClick={() => setSelectedIndex(index)}
                          >
                            <DeviceIcon
                              variant={device.Type as DeviceElementType}
                              className="h-5 w-5 shrink-0"
                            />
                            <span className="flex min-w-0 grow flex-col group-disabled:line-through group-disabled:opacity-50">
                              <span className="truncate font-medium">
                                {device.Name}
                              </span>
                              <span className="text-muted-foreground text-xs">
                                {t(`Types.${device.Type}`, {
                                  defaultValue: device.Type,
                                })}
                              </span>
                            </span>
                            {change && (
                              <Badge variant="secondary">
                                {t(
                                  `ControllerManagement.DeviceConfiguration.${change}`,
                                )}
                              </Badge>
                            )}
                            <span className="text-muted-foreground shrink-0 text-xs tabular-nums">
                              {device.Type === "LcdDisplay"
                                ? formatI2CAddress(device.Address)
                                : getDevicePins(device).join(" · ")}
                            </span>
                          </button>
                        </li>
                      ))}
                    </ul>
                  </ScrollArea>
                )}
                {selectedDevice && (
                  <div className="w-96 shrink-0">
                    <ErrorBoundary FallbackComponent={ErrorFallback}>
                      <DeviceForm
                        device={selectedDevice}
                        devices={devices ?? []}
                        pins={controller?.Pins ?? []}
                        readOnlyReason={readOnlyReason}
                        onChange={updateSelectedDevice}
                        onRemove={removeSelectedDevice}
                      />
                    </ErrorBoundary>
                  </div>
                )}
              </div>
            )}
            {changeCount > 0 && (
              <div className="border-border mt-auto flex flex-row items-center justify-between gap-4 border-t pt-4">
                <span className="text-muted-foreground text-sm">
                  {t(
                    "ControllerManagement.DeviceConfiguration.PendingChanges",
                    {
                      count: changeCount,
                    },
                  )}
                </span>
                <Button variant="secondary" onClick={discardChanges}>
                  {t("Dialog.General.DiscardChanges")}
                </Button>
              </div>
            )}
          </>
        )}
      </CardContent>
      <ErrorBoundary FallbackComponent={ErrorFallback}>
        <AddDeviceDrawer
          open={isAddDeviceOpen}
          onOpenChange={setIsAddDeviceOpen}
          controller={controller}
          devices={devices ?? []}
          onAdd={addDevice}
        />
      </ErrorBoundary>
    </Card>
  )
}

export default DeviceConfigurationEditor
