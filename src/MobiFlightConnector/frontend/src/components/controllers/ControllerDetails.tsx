import ConfirmationDialog from "@/components/ConfirmationDialog"
import ConnectionStatusBadge from "@/components/controllers/ConnectionStatusBadge"
import ControllerEnabledSwitch from "@/components/controllers/ControllerEnabledSwitch"
import FirmwareJobProgress from "@/components/controllers/FirmwareJobProgress"
import FirmwareJobSucceeded from "@/components/controllers/FirmwareJobSucceeded"
import DeviceIcon from "@/components/icons/DeviceIcon"
import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import TwoStateIcon from "@/components/icons/TwoStateIcon"
import ControllerIcon from "@/components/project/ControllerIcon"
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
import { Label } from "@/components/ui/label"
import { Progress } from "@/components/ui/progress"
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  canBeDisabled,
  firmwareJobStartedOn,
  getAnalogInputMaxValue,
  getConnectionStatus,
  getControllerType,
  getFirmwareAction,
  getShiftRegisterPins,
  removeFirmware,
  retryFirmwareJob,
  updateFirmware,
} from "@/lib/controller"
import { createDeviceTestItem, useDeviceTest } from "@/lib/hooks/useDeviceTest"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { useInputEvents } from "@/lib/hooks/useInputEvents"
import { useSucceededFirmwareJobs } from "@/lib/hooks/useSucceededFirmwareJobs"
import messageExchange from "@/lib/messageExchange"
import { cn } from "@/lib/utils"
import { useControllerStore } from "@/stores/controllerStore"
import { useExecutionStateStore } from "@/stores/executionStateStore"
import { CommandRemoveController } from "@/types/commands"
import { DeviceReference, OutputDeviceType } from "@/types/controller"
import { DeviceElementType } from "@/types/deviceElements"
import { OutputDeviceTypes } from "@/types/typesOptions"
import {
  IconCircleCheck,
  IconFlask,
  IconPlayerStopFilled,
  IconTrash,
  IconX,
} from "@tabler/icons-react"
import { Fragment, ReactNode, useState } from "react"
import { useTranslation } from "react-i18next"
import { Link, Outlet, useNavigate, useParams } from "react-router"

// Inputs first, then outputs; types not listed here are shown last
const deviceTypeOrder = [
  "Button",
  "Encoder",
  "AnalogInput",
  "InputShiftRegister",
  "InputMultiplexer",
  "Output",
  "LedModule",
  "LcdDisplay",
  "Servo",
  "Stepper",
  "ShiftRegister",
  "CustomDevice",
]

const sortIndex = (type: string) => {
  const index = deviceTypeOrder.indexOf(type)
  return index === -1 ? deviceTypeOrder.length : index
}

type DeviceSection = {
  type: string
  /** Set for the section of one output shift register */
  shiftRegister?: DeviceReference
  devices: DeviceReference[]
}

/**
 * Splits devices into one section per type.
 * The device list keeps an output shift register as one device, because an output config
 * sends all its pins in one call; here every shift register gets its own section with one output per pin.
 */
const toDeviceSections = (devices: DeviceReference[]): DeviceSection[] => {
  const devicesByType = new Map<string, DeviceReference[]>()
  const shiftRegisterSections: DeviceSection[] = []

  devices.forEach((device) => {
    const pinCount = device.Capabilities?.Pins
    if (device.Type === "ShiftRegister" && pinCount) {
      shiftRegisterSections.push({
        type: device.Type,
        shiftRegister: device,
        devices: getShiftRegisterPins(pinCount).map((pin) => ({
          Name: `${device.Name}:${pin}`,
          Label: pin,
          Type: "Output",
        })),
      })
      return
    }
    devicesByType.set(device.Type, [
      ...(devicesByType.get(device.Type) ?? []),
      device,
    ])
  })

  const typeSections = [...devicesByType.entries()].map(([type, devices]) => ({
    type,
    devices,
  }))
  // sort is stable, so shift registers keep the order of the device list
  return [...typeSections, ...shiftRegisterSections].sort(
    (a, b) => sortIndex(a.type) - sortIndex(b.type),
  )
}

/** The details of the controller in the route, shown next to the controller list */
const ControllerDetails = () => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("controller-details")
  const navigate = useNavigate()
  const { serial } = useParams()
  const controller = useControllerStore((state) =>
    state.allControllers.find(
      (c) => c.Serial === serial || firmwareJobStartedOn(c, serial),
    ),
  )
  const succeededFirmwareJobs = useSucceededFirmwareJobs()
  const isConnected =
    !!controller && getConnectionStatus(controller) !== "Disconnected"
  const inputStates = useInputEvents(controller?.Serial, isConnected)
  const { testedDevice, startTest, stopTest } = useDeviceTest(
    controller?.Serial,
  )
  const [isRemoveDialogOpen, setIsRemoveDialogOpen] = useState(false)
  const [isRemoveFirmwareDialogOpen, setIsRemoveFirmwareDialogOpen] =
    useState(false)

  const closeDetails = () => navigate("/controllers", { replace: true })

  // only a controller that is not connected can be removed,
  // a connected one would show up again right away
  const removeController = () => {
    if (!controller) return
    messageExchange.publish({
      key: "CommandRemoveController",
      payload: { Serial: controller.Serial },
    } as CommandRemoveController)
    setIsRemoveDialogOpen(false)
    closeDetails()
  }

  const removeControllerFirmware = () => {
    if (!controller) return
    removeFirmware(controller.Serial)
    setIsRemoveFirmwareDialogOpen(false)
  }

  const header = (
    <CardHeader>
      <div className="flex flex-row items-start justify-between gap-4">
        <div className="flex flex-col gap-2">
          <CardTitle>
            <h2>
              {controller?.Name ?? t("ControllerManagement.Details.NotFound")}
            </h2>
          </CardTitle>
          {controller && (
            <CardDescription>
              {t(
                `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
              )}
            </CardDescription>
          )}
        </div>
        <div className="flex flex-row items-center gap-2">
          <Button variant="ghost" size="icon" onClick={closeDetails}>
            <IconX />
            <span className="sr-only">{t("General.Close")}</span>
          </Button>
        </div>
      </div>
    </CardHeader>
  )

  if (!controller) {
    return (
      <Card className="flex grow flex-col overflow-hidden border-none shadow-none">
        {header}
        <CardContent>
          <p className="text-muted-foreground">
            {t("ControllerManagement.Details.NotFoundHint")}
          </p>
        </CardContent>
      </Card>
    )
  }

  const connectionStatus = getConnectionStatus(controller)
  const deviceSections = toDeviceSections(controller.Devices ?? [])
  const analogInputMaxValue = getAnalogInputMaxValue(controller.Serial)

  const controllerType = getControllerType(controller.Serial)
  const isRunning = useExecutionStateStore((state) => state.isRunning)
  const { FirmwareJob: job } = controller
  const runningJob = job && !job.Failed ? job : undefined
  const failedJob = job?.Failed ? job : undefined
  const succeededStep = succeededFirmwareJobs[controller.Serial]
  const installRoute = `/controllers/${encodeURIComponent(controller.Serial)}/install`
  const metaInfo: { label: string; value: ReactNode }[] = [
    {
      label: t("ControllerManagement.Details.Type"),
      value: t(`ControllerManagement.Type.${controllerType}`),
    },
    // Serial ports without MobiFlight firmware have no serial of their own
    controllerType === "SerialPort"
      ? {
          label: t("ControllerManagement.Details.Port"),
          value: controller.Port,
        }
      : {
          label: t("ControllerManagement.Details.Serial"),
          value: (
            <span className="block truncate" title={controller.Serial}>
              {controller.Serial}
            </span>
          ),
        },
    ...(controller.VendorId && controller.ProductId
      ? [
          {
            label: t("ControllerManagement.Details.VidPid"),
            value: `${controller.VendorId} / ${controller.ProductId}`,
          },
        ]
      : []),
    ...(controller.DefinitionVariants && controller.DefinitionVariants.length > 1
      ? [
          {
            label: t("ControllerManagement.Details.ProtocolVariant"),
            value: (
              <div className="flex min-w-0 flex-col gap-2 py-1">
                <RadioGroup
                  aria-label={t("ControllerManagement.Details.ProtocolVariant")}
                  disabled={isRunning || controller.Enabled === false}
                  value={controller.DefinitionId ?? ""}
                  onValueChange={(newVariant) => {
                    messageExchange.publish({
                      key: "CommandUpdateControllerSettings",
                      payload: {
                        Serial: controller.Serial,
                        Enabled: controller.Enabled ?? true,
                        DefinitionId: newVariant,
                      },
                    })
                  }}
                >
                  {controller.DefinitionVariants.map((variant) => {
                    const id = `variant-${controller.Serial}-${variant.DefinitionId || "default"}`
                    return (
                      <div
                        key={variant.DefinitionId}
                        className="flex items-center gap-2"
                      >
                        <RadioGroupItem
                          value={variant.DefinitionId}
                          id={id}
                        />
                        <Label
                          htmlFor={id}
                          className="cursor-pointer font-normal leading-snug"
                        >
                          {variant.DisplayName}
                        </Label>
                      </div>
                    )
                  })}
                </RadioGroup>
                <p className="text-muted-foreground text-xs leading-snug">
                  {isRunning
                    ? t("ControllerManagement.Details.ProtocolVariantRunningHint")
                    : t("ControllerManagement.Details.ProtocolVariantHint")}
                </p>
              </div>
            ),
          },
          {
            label: t("ControllerManagement.Details.ActiveDefinition"),
            value: (
              <Badge variant="secondary" className="w-fit font-normal">
                {controller.DefinitionVariants.find(
                  (v) => v.DefinitionId === (controller.DefinitionId ?? ""),
                )?.DisplayName ||
                  controller.DefinitionId ||
                  "Standard (Default)"}
              </Badge>
            ),
          },
        ]
      : []),
    ...(controller.Firmware
      ? [
          {
            label: t("ControllerManagement.Details.Firmware"),
            value: (
              <span className="flex flex-row flex-wrap items-center gap-x-2 leading-9">
                {controller.Firmware.Current ?? "-"}
                {runningJob ? (
                  <FirmwareJobProgress
                    job={runningJob}
                    label={controller.Name}
                    className="w-72"
                  />
                ) : succeededStep ? (
                  <FirmwareJobSucceeded step={succeededStep} />
                ) : failedJob ? (
                  <>
                    <span className="text-destructive">
                      {t(
                        `ControllerManagement.FirmwareJob.Steps.${failedJob.Step}.Failed`,
                      )}
                    </span>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => retryFirmwareJob(controller.Serial)}
                    >
                      {t("ControllerManagement.FirmwareJob.TryAgain")}
                    </Button>
                  </>
                ) : controller.Firmware.UpdateAvailable ? (
                  <>
                    <span className="text-muted-foreground">
                      {t(
                        "ControllerManagement.Details.FirmwareUpdateAvailable",
                        { version: controller.Firmware.Latest },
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
                ) : (
                  <>
                    <IconCircleCheck
                      className="size-5 stroke-green-600"
                      aria-hidden
                    />
                    <span className="sr-only">
                      {t("ControllerManagement.Details.FirmwareUpToDate")}
                    </span>
                  </>
                )}
                {!runningJob &&
                  !succeededStep &&
                  controller.Firmware.CanResetBoard && (
                    <>
                      <Button
                        variant="destructive"
                        size="sm"
                        onClick={() => setIsRemoveFirmwareDialogOpen(true)}
                      >
                        {t("ControllerManagement.Details.RemoveFirmware.Label")}
                      </Button>
                      <ConfirmationDialog
                        open={isRemoveFirmwareDialogOpen}
                        onOpenChange={setIsRemoveFirmwareDialogOpen}
                        title={t(
                          "ControllerManagement.Details.RemoveFirmware.Title",
                          { name: controller.Name },
                        )}
                        description={t(
                          "ControllerManagement.Details.RemoveFirmware.Description",
                        )}
                        keepEditingLabel={t(
                          "ControllerManagement.Details.RemoveFirmware.Keep",
                        )}
                        keepEditing={() => setIsRemoveFirmwareDialogOpen(false)}
                        discardChangesLabel={t(
                          "ControllerManagement.Details.RemoveFirmware.Label",
                        )}
                        discardChanges={removeControllerFirmware}
                      />
                    </>
                  )}
              </span>
            ),
          },
        ]
      : []),
    ...(getFirmwareAction(controller) === "Install"
      ? [
          {
            label: t("ControllerManagement.Details.Firmware"),
            value: (
              <span className="flex flex-row flex-wrap items-center gap-x-2 leading-9">
                {runningJob ? (
                  <FirmwareJobProgress
                    job={runningJob}
                    label={controller.Name}
                    className="w-72"
                  />
                ) : succeededStep ? (
                  <FirmwareJobSucceeded step={succeededStep} />
                ) : failedJob ? (
                  <>
                    <span className="text-destructive">
                      {t(
                        `ControllerManagement.FirmwareJob.Steps.${failedJob.Step}.Failed`,
                      )}
                    </span>
                    <Button variant="outline" size="sm" asChild>
                      <Link to={installRoute} replace>
                        {t("ControllerManagement.FirmwareJob.TryAgain")}
                      </Link>
                    </Button>
                  </>
                ) : (
                  <Button variant="secondary" size="sm" asChild>
                    <Link to={installRoute} replace>
                      <FirmwareActionIcon action="Install" />
                      {t("ControllerManagement.Details.InstallFirmware")}
                    </Link>
                  </Button>
                )}
              </span>
            ),
          },
        ]
      : []),
    ...(canBeDisabled(controller.Serial)
      ? [
          {
            label: t("ControllerManagement.Details.Enabled"),
            value: (
              <span className="flex flex-row items-center">
                <ControllerEnabledSwitch controller={controller} />
              </span>
            ),
          },
        ]
      : []),
    {
      label: t("ControllerManagement.Details.Status"),
      value:
        connectionStatus === "Busy" ? (
          <div className="flex flex-col items-start pb-2">
            <span className="flex h-9 flex-row items-center">
              <ConnectionStatusBadge controller={controller} />
            </span>
            <Alert role="status" className="p-3 text-xs break-normal">
              {t("ControllerManagement.Details.BusyHint")}
            </Alert>
          </div>
        ) : isConnected ? (
          <span className="flex flex-row items-center">
            <ConnectionStatusBadge controller={controller} />
          </span>
        ) : (
          // a controller that is not connected can be removed from the list
          <span className="flex flex-row items-center gap-3">
            <ConnectionStatusBadge controller={controller} />
            <Button
              variant="secondary"
              size="sm"
              onClick={() => setIsRemoveDialogOpen(true)}
            >
              <IconTrash />
              {t("Dialog.General.Remove")}
            </Button>
            <ConfirmationDialog
              open={isRemoveDialogOpen}
              onOpenChange={setIsRemoveDialogOpen}
              title={t("ControllerManagement.Details.Remove.Title")}
              description={t("ControllerManagement.Details.Remove.Description")}
              keepEditingLabel={t("Dialog.General.Cancel")}
              keepEditing={() => setIsRemoveDialogOpen(false)}
              discardChangesLabel={t("Dialog.General.Remove")}
              discardChanges={removeController}
            />
          </span>
        ),
    },
  ]

  return (
    <Card
      className="flex grow flex-col overflow-hidden border-none shadow-none"
      data-testid="controller-details"
    >
      {header}
      <CardContent className="flex min-h-0 grow flex-col">
        {/* 4px extra on both sides, so the ring of a highlighted device is not cut off */}
        <ScrollArea className="-mx-1 min-h-0 grow">
          <div className="flex flex-col gap-8 pr-4 pl-1">
            <section
              className="flex flex-row items-start gap-6"
              aria-label={t("ControllerManagement.Details.Label")}
            >
              <ControllerIcon
                controller={controller}
                className="h-64 w-64 shrink-0 rounded-lg p-2 [&_img]:object-contain"
              />
              <dl className="grid min-w-0 flex-1 auto-rows-[minmax(2.25rem,auto)] grid-cols-[auto_minmax(0,1fr)] items-center gap-x-6 text-sm">
                {metaInfo.map(({ label, value }) => (
                  <Fragment key={label}>
                    <dt className="text-muted-foreground self-start leading-9">
                      {label}
                    </dt>
                    <dd className="min-w-0 break-words">{value}</dd>
                  </Fragment>
                ))}
              </dl>
            </section>

            {/* compatible controllers have no devices until they get the MobiFlight firmware */}
            {controllerType !== "SerialPort" && (
              <section
                className="flex flex-col gap-4"
                aria-labelledby="controller-devices-heading"
              >
                <h3
                  id="controller-devices-heading"
                  className="text-xl font-semibold"
                >
                  {t("ControllerManagement.Details.Devices")}
                </h3>
                {connectionStatus === "Disconnected" ? (
                  <p className="text-muted-foreground">
                    {t("ControllerManagement.Devices.Disconnected")}
                  </p>
                ) : deviceSections.length === 0 ? (
                  <p className="text-muted-foreground">
                    {t("ControllerManagement.Devices.Empty")}
                  </p>
                ) : (
                  deviceSections.map(({ type, shiftRegister, devices }) => {
                    const typeLabel = t(`Types.${type}`, { defaultValue: type })
                    const sectionLabel = shiftRegister
                      ? `${typeLabel} "${shiftRegister.Label || shiftRegister.Name}"`
                      : typeLabel
                    return (
                      <div key={sectionLabel} className="flex flex-col gap-2">
                        <h4 className="text-muted-foreground text-sm font-semibold">
                          {`${sectionLabel} (${devices.length})`}
                        </h4>
                        <ul
                          className="grid grid-cols-[repeat(auto-fill,minmax(12rem,1fr))] gap-2"
                          aria-label={sectionLabel}
                        >
                          {devices.map((device) => {
                            const label = device.Label || device.Name
                            const inputState = inputStates[device.Name]
                            const isOutput = OutputDeviceTypes.includes(
                              device.Type as OutputDeviceType,
                            )
                            const isTested = testedDevice === device.Name
                            return (
                              <li
                                key={device.Name ?? device.Label}
                                className={cn(
                                  "group/device border-border bg-card flex flex-col gap-2 rounded-md border px-3 py-2 text-sm",
                                  // appears at once, fades out quickly
                                  inputState?.active
                                    ? "dark:border-cfginput dark:bg-cfginput/30 dark:ring-cfginput/50 border-teal-500 bg-teal-500/10 ring-3 ring-teal-500/5"
                                    : "hover:bg-muted/40 transition duration-500 ease-out motion-reduce:transition-none",
                                )}
                                title={label}
                                data-active={inputState?.active || undefined}
                                data-testing={isTested || undefined}
                              >
                                <div className="flex flex-row items-center gap-2">
                                  <DeviceIcon
                                    variant={device.Type as DeviceElementType}
                                    className="h-5 w-5 shrink-0"
                                  />
                                  <span className="truncate">{label}</span>
                                  {inputState?.event && (
                                    <span className="text-muted-foreground ml-auto shrink-0 text-xs">
                                      {t(`InputEvent.${inputState.event}`, {
                                        defaultValue: inputState.event,
                                      })}
                                    </span>
                                  )}
                                  {isOutput && (
                                    <Button
                                      variant="outline"
                                      size="icon"
                                      // always findable but quiet; a full button on hover, on keyboard focus
                                      // and on touch screens
                                      className={cn(
                                        "group/test -my-1 ml-auto size-7 shrink-0 border-transparent bg-transparent [&_svg]:size-5",
                                        "group-hover/device:border-input group-hover/device:bg-background",
                                        "focus-visible:border-input focus-visible:bg-background",
                                        "[@media(hover:none)]:border-input [@media(hover:none)]:bg-background",
                                      )}
                                      onClick={() =>
                                        isTested
                                          ? stopTest()
                                          : startTest(
                                              device.Name,
                                              createDeviceTestItem(
                                                controller,
                                                device,
                                                shiftRegister,
                                              ),
                                            )
                                      }
                                    >
                                      <TwoStateIcon
                                        state={isTested}
                                        primaryIcon={IconFlask}
                                        secondaryIcon={IconPlayerStopFilled}
                                        primaryClassName="stroke-muted-foreground group-hover/device:stroke-sky-600 group-focus-visible/test:stroke-sky-600 [@media(hover:none)]:stroke-sky-600"
                                        secondaryClassName="fill-red-700 stroke-red-700"
                                      />
                                      <span className="sr-only">
                                        {isTested
                                          ? t("Project.Execution.Test.Stop")
                                          : t("Project.Execution.Test.Label")}
                                      </span>
                                    </Button>
                                  )}
                                </div>
                                {device.Type === "AnalogInput" && (
                                  <Progress
                                    // the backend sends no position before the first move, so it starts in the middle
                                    value={
                                      inputState
                                        ? (inputState.value /
                                            analogInputMaxValue) *
                                          100
                                        : 50
                                    }
                                    className="h-1.5"
                                    aria-label={label}
                                  />
                                )}
                              </li>
                            )
                          })}
                        </ul>
                      </div>
                    )
                  })
                )}
              </section>
            )}
          </div>
        </ScrollArea>
      </CardContent>
      {/* the install drawer */}
      <Outlet />
    </Card>
  )
}

export default ControllerDetails
