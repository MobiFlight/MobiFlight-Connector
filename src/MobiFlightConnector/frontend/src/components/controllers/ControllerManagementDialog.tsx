import ControllerManagementFilter, {
  ControllerTypeFilter,
} from "@/components/controllers/ControllerManagementFilter"
import ConnectionStatusBadge from "@/components/controllers/ConnectionStatusBadge"
import ControllerEnabledSwitch from "@/components/controllers/ControllerEnabledSwitch"
import ControllerSupportSwitches from "@/components/controllers/ControllerSupportSwitches"
import FirmwareJobProgress from "@/components/controllers/FirmwareJobProgress"
import FirmwareJobSucceeded from "@/components/controllers/FirmwareJobSucceeded"
import UpdateAllFirmwareButton from "@/components/controllers/UpdateAllFirmwareButton"
import FirmwareActionIcon from "@/components/icons/FirmwareActionIcon"
import ControllerIcon from "@/components/project/ControllerIcon"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { ScrollArea } from "@/components/ui/scroll-area"
import {
  firmwareJobStartedOn,
  getConnectionStatus,
  getControllerType,
  getFirmwareAction,
  getNameForSorting,
  openClassicControllerSettings,
  retryFirmwareJob,
  updateFirmware,
} from "@/lib/controller"
import SplitViewLayout from "@/components/SplitViewLayout"
import { useAppMessage } from "@/lib/hooks/appMessage"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { useSucceededFirmwareJobs } from "@/lib/hooks/useSucceededFirmwareJobs"
import { cn } from "@/lib/utils"
import { useControllerStore } from "@/stores/controllerStore"
import { FirmwareJobFinished } from "@/types/messages"
import { IconArrowRight, IconChevronLeft } from "@tabler/icons-react"
import { useState } from "react"
import { useTranslation } from "react-i18next"
import { Link, useNavigate, useOutlet, useParams } from "react-router"

type ControllerManagementDialogProps = {
  /** The path of the page the controller management was opened from */
  previousPage: string
}

const ControllerManagementDialog = ({
  previousPage,
}: ControllerManagementDialogProps) => {
  const { t } = useTranslation("controller-management")
  const { trigger } = useErrorFallbackTest()
  trigger("controller-management")
  const controllers = useControllerStore((state) => state.allControllers)
  const succeededFirmwareJobs = useSucceededFirmwareJobs()
  const navigate = useNavigate()
  // The details of the selected controller slide in next to the list
  const { serial: selectedSerial } = useParams()
  const details = useOutlet()

  // A user who is still on the controller follows it to its new serial
  useAppMessage("FirmwareJobFinished", (message) => {
    const { Serial, ControllerSerial, Step } =
      message.payload as FirmwareJobFinished
    if (Serial !== selectedSerial || Step === "UpdateFirmware") return
    const route = `/controllers/${encodeURIComponent(ControllerSerial)}`
    navigate(Step === "InstallFirmware" ? `${route}/config/0` : route, {
      replace: true,
      state: { succeededStep: Step },
    })
  })

  // Temporary until all controller settings are migrated (issue #1694)
  const [activeType, setActiveType] = useState<ControllerTypeFilter>("all")
  const [searchText, setSearchText] = useState("")

  const availableTypes = controllers.map((c) => getControllerType(c.Serial))
  const normalizedSearchText = searchText.trim().toLowerCase()

  const filteredControllers = controllers
    .filter(
      (c) => activeType === "all" || getControllerType(c.Serial) === activeType,
    )
    .filter((c) => c.Name.toLowerCase().includes(normalizedSearchText))
    .sort((a, b) => getNameForSorting(a).localeCompare(getNameForSorting(b)))

  return (
    <SplitViewLayout>
      <SplitViewLayout.Left>
        <Card
          className="border-shadow-none flex min-h-0 grow flex-col overflow-hidden border-none shadow-none"
          data-testid="controller-management"
        >
          <CardHeader>
            <div className="flex flex-row items-start justify-between gap-4">
              <div className="flex flex-row items-start gap-2">
                <Button
                  variant="ghost"
                  size="icon"
                  onClick={() => navigate(previousPage)}
                >
                  <IconChevronLeft />
                  <span className="sr-only">{t("Dialog.General.GoBack")}</span>
                </Button>
                <div className="flex flex-col gap-2">
                  <CardTitle>
                    <h2>{t("MainMenu.Extras.ManageControllers")}</h2>
                  </CardTitle>
                  <CardDescription>
                    {t("ControllerManagement.Description")}
                  </CardDescription>
                </div>
              </div>
              <div className="flex flex-row items-start gap-6">
                <ControllerSupportSwitches />
                <Button
                  variant="outline"
                  onClick={() => openClassicControllerSettings()}
                >
                  {t("ControllerManagement.OpenClassicSettings")}
                </Button>
              </div>
            </div>
          </CardHeader>
          <CardContent className="flex min-h-0 grow flex-col pr-3">
            <div className="flex flex-row items-start justify-between gap-2 pr-3">
              <ControllerManagementFilter
                availableTypes={availableTypes}
                activeType={activeType}
                onTypeChange={setActiveType}
                searchText={searchText}
                onSearchTextChange={setSearchText}
              />
              <UpdateAllFirmwareButton controllers={controllers} />
            </div>
            {controllers.length === 0 ? (
              <p className="text-muted-foreground">
                {t("ControllerManagement.List.Empty")}
              </p>
            ) : filteredControllers.length === 0 ? (
              <p className="text-muted-foreground">
                {t("ControllerManagement.List.NoMatch")}
              </p>
            ) : (
              <ScrollArea className="min-h-0 grow">
                <ul
                  className="flex flex-col gap-2 pr-3"
                  aria-label={t("ControllerManagement.List.Label")}
                >
                  {filteredControllers.map((controller) => {
                    const firmwareAction = getFirmwareAction(controller)
                    const firmwareActionLabel =
                      firmwareAction === "Update"
                        ? t("ControllerManagement.Details.UpdateFirmware")
                        : t("ControllerManagement.Details.InstallFirmware")
                    const { FirmwareJob: job } = controller
                    // While a job runs, the row shows only picture, name and type, and nothing in it can be changed
                    const runningJob = job && !job.Failed ? job : undefined
                    const failedJob = job?.Failed ? job : undefined
                    const succeededStep =
                      succeededFirmwareJobs[controller.Serial]
                    const installRoute = `/controllers/${encodeURIComponent(controller.Serial)}/install`
                    const isSelected =
                      controller.Serial === selectedSerial ||
                      firmwareJobStartedOn(controller, selectedSerial)
                    return (
                      <li
                        key={controller.Serial}
                        aria-busy={runningJob ? "true" : undefined}
                        aria-current={isSelected ? "true" : undefined}
                        className="border-border bg-card hover:bg-muted/40 aria-[current=true]:bg-primary/10 aria-[current=true]:border-primary relative flex flex-row items-center gap-4 rounded-md border p-3"
                      >
                        <ControllerIcon
                          controller={controller}
                          className={cn(
                            "h-12 w-12",
                            getConnectionStatus(controller) ===
                              "Disconnected" && "opacity-60",
                          )}
                        />
                        <div className="flex min-w-0 grow flex-col gap-1">
                          {/* The link covers the whole row and the quick actions sit above it */}
                          <Link
                            to={`/controllers/${encodeURIComponent(controller.Serial)}`}
                            className="truncate font-semibold after:absolute after:inset-0"
                          >
                            {controller.Name}
                          </Link>
                          <div className="flex flex-row flex-wrap items-center gap-2">
                            {!runningJob && (
                              <ConnectionStatusBadge controller={controller} />
                            )}
                            <Badge variant="secondary">
                              {t(
                                `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
                              )}
                            </Badge>
                            {controller.Port && !runningJob && (
                              <span className="text-muted-foreground text-sm">
                                {controller.Port}
                              </span>
                            )}
                          </div>
                        </div>
                        {runningJob ? (
                          <FirmwareJobProgress
                            job={runningJob}
                            label={controller.Name}
                            className="w-72 shrink-0"
                          />
                        ) : succeededStep ? (
                          // like the progress, the success takes the place of the actions until it's gone
                          <FirmwareJobSucceeded
                            step={succeededStep}
                            className="shrink-0"
                          />
                        ) : (
                          <>
                            {failedJob ? (
                              <>
                                {/* the failure takes the place of the progress bar */}
                                <span className="text-destructive text-sm">
                                  {t(
                                    `ControllerManagement.FirmwareJob.Steps.${failedJob.Step}.Failed`,
                                  )}
                                </span>
                                {failedJob.Step === "InstallFirmware" ? (
                                  // installing again starts with picking the firmware
                                  <Button
                                    variant="outline"
                                    size="sm"
                                    className="relative"
                                    asChild
                                  >
                                    <Link
                                      to={installRoute}
                                      replace={isSelected}
                                    >
                                      {t(
                                        "ControllerManagement.FirmwareJob.TryAgain",
                                      )}
                                    </Link>
                                  </Button>
                                ) : (
                                  <Button
                                    variant="outline"
                                    size="sm"
                                    className="relative"
                                    onClick={() =>
                                      retryFirmwareJob(controller.Serial)
                                    }
                                  >
                                    {t(
                                      "ControllerManagement.FirmwareJob.TryAgain",
                                    )}
                                  </Button>
                                )}
                              </>
                            ) : (
                              firmwareAction && (
                                <>
                                  {firmwareAction === "Update" && (
                                    // the version change is only of interest while the firmware is outdated
                                    <span className="text-muted-foreground flex flex-row items-center gap-1 text-xs">
                                      {controller.Firmware?.Current}
                                      <IconArrowRight
                                        className="size-3"
                                        aria-hidden="true"
                                      />
                                      {controller.Firmware?.Latest}
                                    </span>
                                  )}
                                  {firmwareAction === "Update" ? (
                                    <Button
                                      variant="ghost"
                                      size="sm"
                                      className="relative"
                                      onClick={() =>
                                        updateFirmware(controller.Serial)
                                      }
                                    >
                                      <FirmwareActionIcon action="Update" />
                                      {firmwareActionLabel}
                                    </Button>
                                  ) : (
                                    <Button
                                      variant="ghost"
                                      size="sm"
                                      className="relative"
                                      asChild
                                    >
                                      <Link
                                        to={installRoute}
                                        replace={isSelected}
                                      >
                                        <FirmwareActionIcon action="Install" />
                                        {firmwareActionLabel}
                                      </Link>
                                    </Button>
                                  )}
                                </>
                              )
                            )}
                            <div className="relative flex w-10 justify-end">
                              <ControllerEnabledSwitch
                                controller={controller}
                              />
                            </div>
                          </>
                        )}
                      </li>
                    )
                  })}
                </ul>
              </ScrollArea>
            )}
          </CardContent>
        </Card>
      </SplitViewLayout.Left>
      <SplitViewLayout.Right resetKey={selectedSerial}>
        {/* the outlet is never empty, not even without a selected controller */}
        {selectedSerial && details}
      </SplitViewLayout.Right>
    </SplitViewLayout>
  )
}

export default ControllerManagementDialog
