import ControllerManagementFilter, {
  ControllerTypeFilter,
} from "@/components/controllers/ControllerManagementFilter"
import ControllerEnabledSwitch from "@/components/controllers/ControllerEnabledSwitch"
import ControllerSupportSwitches from "@/components/controllers/ControllerSupportSwitches"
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
import { getControllerType } from "@/lib/controller"
import { cn } from "@/lib/utils"
import messageExchange from "@/lib/messageExchange"
import { useControllerStore } from "@/stores/controllerStore"
import { IconChevronLeft } from "@tabler/icons-react"
import { useState } from "react"
import { useTranslation } from "react-i18next"
import { Link, useNavigate, useOutlet, useParams } from "react-router"

const ControllerManagementDialog = () => {
  const { t } = useTranslation("controller-management")
  const controllers = useControllerStore((state) => state.allControllers)
  const navigate = useNavigate()
  // The details of the selected controller slide in next to the list
  const { serial: selectedSerial } = useParams()
  const details = useOutlet()

  // Temporary until all controller settings are migrated (issue #1694)
  const openClassicControllerSettings = () => {
    messageExchange.publish({
      key: "CommandMainMenu",
      payload: { action: "extras.serials" },
    })
  }

  const [activeType, setActiveType] = useState<ControllerTypeFilter>("all")
  const [searchText, setSearchText] = useState("")

  const availableTypes = controllers.map((c) => getControllerType(c.Serial))
  const normalizedSearchText = searchText.trim().toLowerCase()

  const filteredControllers = controllers
    .filter(
      (c) => activeType === "all" || getControllerType(c.Serial) === activeType,
    )
    .filter((c) => c.Name.toLowerCase().includes(normalizedSearchText))
    .sort((a, b) => a.Name.localeCompare(b.Name))

  return (
    <div className="flex grow flex-row overflow-hidden">
      <Card
        className="border-shadow-none flex min-w-0 flex-1 flex-col overflow-hidden border-none shadow-none"
        data-testid="controller-management"
      >
        <CardHeader>
          <div className="flex flex-row items-start justify-between gap-4">
            <div className="flex flex-row items-start gap-2">
              <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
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
              <Button variant="outline" onClick={openClassicControllerSettings}>
                {t("ControllerManagement.OpenClassicSettings")}
              </Button>
            </div>
          </div>
        </CardHeader>
        <CardContent className="flex min-h-0 grow flex-col">
          <ControllerManagementFilter
            availableTypes={availableTypes}
            activeType={activeType}
            onTypeChange={setActiveType}
            searchText={searchText}
            onSearchTextChange={setSearchText}
          />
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
                {filteredControllers.map((controller) => (
                  <li
                    key={controller.Serial}
                    aria-current={
                      controller.Serial === selectedSerial ? "true" : undefined
                    }
                    className="border-border bg-card hover:bg-accent aria-[current=true]:bg-accent aria-[current=true]:border-primary relative flex flex-row items-center gap-4 rounded-md border p-3"
                  >
                    <ControllerIcon
                      controller={controller}
                      className={cn(
                        "h-12 w-12",
                        controller.Connected === false && "opacity-60",
                      )}
                    />
                    {/* The link covers the whole row and the switch sits above it.
                      The details replace the history entry: they are a selection on this page */}
                    <Link
                      to={`/controllers/${encodeURIComponent(controller.Serial)}`}
                      replace
                      className="grow truncate font-semibold after:absolute after:inset-0"
                    >
                      {controller.Name}
                    </Link>
                    {controller.Connected === false && (
                      <Badge variant="outline">
                        {t("ControllerManagement.Status.Disconnected")}
                      </Badge>
                    )}
                    {controller.Enabled === false && (
                      <Badge variant="secondary">
                        {t("ControllerManagement.Status.Disabled")}
                      </Badge>
                    )}
                    {controller.Port && (
                      <span className="text-muted-foreground text-sm">
                        {controller.Port}
                      </span>
                    )}
                    <span className="text-muted-foreground text-sm">
                      {t(
                        `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
                      )}
                    </span>
                    <div className="relative flex w-10 justify-end">
                      <ControllerEnabledSwitch controller={controller} />
                    </div>
                  </li>
                ))}
              </ul>
            </ScrollArea>
          )}
        </CardContent>
      </Card>
      {details && (
        <div className="animate-in slide-in-from-right border-border flex w-1/2 flex-col overflow-hidden border-l duration-300">
          {details}
        </div>
      )}
    </div>
  )
}

export default ControllerManagementDialog
