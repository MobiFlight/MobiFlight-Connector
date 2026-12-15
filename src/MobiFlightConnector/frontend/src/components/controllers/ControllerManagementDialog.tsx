import ControllerIcon from "@/components/project/ControllerIcon"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { ScrollArea } from "@/components/ui/scroll-area"
import { getControllerType } from "@/lib/controller"
import { useControllerStore } from "@/stores/controllerStore"
import { useTranslation } from "react-i18next"

const ControllerManagementDialog = () => {
  const { t } = useTranslation("controller-management")
  const controllers = useControllerStore((state) => state.controllers)

  const sortedControllers = [...controllers].sort((a, b) =>
    a.Name.localeCompare(b.Name),
  )

  return (
    <Card
      className="border-shadow-none flex grow flex-col overflow-hidden border-none shadow-none"
      data-testid="controller-management"
    >
      <CardHeader>
        <div className="flex flex-col gap-2">
          <CardTitle>
            <h2>{t("MainMenu.Extras.ManageControllers")}</h2>
          </CardTitle>
          <CardDescription>
            {t("ControllerManagement.Description")}
          </CardDescription>
        </div>
      </CardHeader>
      <CardContent className="flex min-h-0 grow flex-col">
        {sortedControllers.length === 0 ? (
          <p className="text-muted-foreground">
            {t("ControllerManagement.List.Empty")}
          </p>
        ) : (
          <ScrollArea className="min-h-0 grow">
            <ul
              className="flex flex-col gap-2 pr-3"
              aria-label={t("ControllerManagement.List.Label")}
            >
              {sortedControllers.map((controller) => (
                <li
                  key={controller.Serial}
                  className="border-border bg-card flex flex-row items-center gap-4 rounded-md border p-3"
                >
                  <ControllerIcon controller={controller} className="h-12 w-12" />
                  <span className="grow truncate font-semibold">
                    {controller.Name}
                  </span>
                  <span className="text-muted-foreground text-sm">
                    {t(
                      `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
                    )}
                  </span>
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
