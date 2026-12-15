import ControllerManagementFilter, {
  ControllerTypeFilter,
} from "@/components/controllers/ControllerManagementFilter"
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
import { Switch } from "@/components/ui/switch"
import { getControllerType } from "@/lib/controller"
import { Controller } from "@/types/controller"
import { cn } from "@/lib/utils"
import messageExchange from "@/lib/messageExchange"
import { useControllerStore } from "@/stores/controllerStore"
import { IconChevronLeft } from "@tabler/icons-react"
import { useState } from "react"
import { useTranslation } from "react-i18next"
import { useNavigate } from "react-router"

const ControllerManagementDialog = () => {
  const { t } = useTranslation("controller-management")
  const controllers = useControllerStore((state) => state.allControllers)
  const navigate = useNavigate()

  const updateControllerEnabled = (
    controller: Controller,
    enabled: boolean,
  ) => {
    messageExchange.publish({
      key: "CommandUpdateControllerSettings",
      payload: { Serial: controller.Serial, Enabled: enabled },
    })
  }

  // Only HID and MIDI controllers can be disabled so far (issue #1694)
  const canBeDisabled = (controller: Controller) =>
    ["Joystick", "Midi"].includes(getControllerType(controller.Serial))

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
    <Card
      className="border-shadow-none flex grow flex-col overflow-hidden border-none shadow-none"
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
                  className="border-border bg-card flex flex-row items-center gap-4 rounded-md border p-3"
                >
                  <ControllerIcon
                    controller={controller}
                    className={cn(
                      "h-12 w-12",
                      controller.Connected === false && "opacity-60",
                    )}
                  />
                  <span className="grow truncate font-semibold">
                    {controller.Name}
                  </span>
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
                  <span className="text-muted-foreground text-sm">
                    {t(
                      `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
                    )}
                  </span>
                  <div className="flex w-10 justify-end">
                    {canBeDisabled(controller) && (
                      <Switch
                        checked={controller.Enabled !== false}
                        aria-label={t("ControllerManagement.EnableController", {
                          name: controller.Name,
                        })}
                        onCheckedChange={(checked) =>
                          updateControllerEnabled(controller, checked)
                        }
                      />
                    )}
                  </div>
                </li>
              ))}
            </ul>
          </ScrollArea>
        )}
      </CardContent>
    </Card>
  )
}

export default ControllerManagementDialog
