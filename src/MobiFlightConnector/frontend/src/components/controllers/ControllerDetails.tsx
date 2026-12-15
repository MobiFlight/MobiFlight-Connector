import ControllerEnabledSwitch from "@/components/controllers/ControllerEnabledSwitch"
import ControllerIcon from "@/components/project/ControllerIcon"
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
import { Controller, DeviceReference } from "@/types/controller"
import { IconChevronLeft } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"
import { useNavigate } from "react-router"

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

const groupDevicesByType = (devices: DeviceReference[]) => {
  const groups = new Map<string, DeviceReference[]>()
  devices.forEach((device) => {
    groups.set(device.Type, [...(groups.get(device.Type) ?? []), device])
  })

  const sortIndex = (type: string) => {
    const index = deviceTypeOrder.indexOf(type)
    return index === -1 ? deviceTypeOrder.length : index
  }

  return [...groups.entries()].sort(([a], [b]) => sortIndex(a) - sortIndex(b))
}

type ControllerDetailsProps = {
  controller: Controller | undefined
}

const ControllerDetails = ({ controller }: ControllerDetailsProps) => {
  const { t } = useTranslation("controller-management")
  const navigate = useNavigate()

  const header = (
    <CardHeader>
      <div className="flex flex-row items-start justify-between gap-4">
        <div className="flex flex-row items-start gap-2">
          <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
            <IconChevronLeft />
            <span className="sr-only">{t("Dialog.General.GoBack")}</span>
          </Button>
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
        </div>
        {controller && <ControllerEnabledSwitch controller={controller} />}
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

  const isConnected = controller.Connected !== false
  const deviceGroups = groupDevicesByType(controller.Devices ?? [])

  const status = [
    t(
      isConnected
        ? "ControllerManagement.Status.Connected"
        : "ControllerManagement.Status.Disconnected",
    ),
    t(
      controller.Enabled !== false
        ? "ControllerManagement.Status.Enabled"
        : "ControllerManagement.Status.Disabled",
    ),
  ].join(" · ")

  const metaInfo = [
    {
      label: t("ControllerManagement.Details.Type"),
      value: t(
        `ControllerManagement.Type.${getControllerType(controller.Serial)}`,
      ),
    },
    {
      label: t("ControllerManagement.Details.Serial"),
      value: controller.Serial,
    },
    { label: t("ControllerManagement.Details.Status"), value: status },
    {
      label: t("ControllerManagement.Details.Devices"),
      value: (controller.Devices ?? []).length,
    },
  ]

  return (
    <Card
      className="flex grow flex-col overflow-hidden border-none shadow-none"
      data-testid="controller-details"
    >
      {header}
      <CardContent className="flex min-h-0 grow flex-col">
        <ScrollArea className="min-h-0 grow">
          <div className="flex flex-col gap-8 pr-3">
            <section
              className="flex flex-row items-start gap-6"
              aria-label={t("ControllerManagement.Details.Label")}
            >
              <ControllerIcon
                controller={controller}
                className="h-40 w-40 rounded-lg p-2"
              />
              <dl className="grid grid-cols-[auto_1fr] gap-x-6 gap-y-2 text-sm">
                {metaInfo.map(({ label, value }) => (
                  <div key={label} className="contents">
                    <dt className="text-muted-foreground">{label}</dt>
                    <dd className="break-all">{value}</dd>
                  </div>
                ))}
              </dl>
            </section>

            <section
              className="flex flex-col gap-4"
              aria-labelledby="controller-devices-heading"
            >
              <h3 id="controller-devices-heading" className="font-semibold">
                {t("ControllerManagement.Details.Devices")}
              </h3>
              {!isConnected ? (
                <p className="text-muted-foreground">
                  {t("ControllerManagement.Devices.Disconnected")}
                </p>
              ) : deviceGroups.length === 0 ? (
                <p className="text-muted-foreground">
                  {t("ControllerManagement.Devices.Empty")}
                </p>
              ) : (
                deviceGroups.map(([type, devices]) => {
                  const typeLabel = t(`Types.${type}`, { defaultValue: type })
                  return (
                    <div key={type} className="flex flex-col gap-2">
                      <h4 className="text-muted-foreground text-sm font-semibold">
                        {`${typeLabel} (${devices.length})`}
                      </h4>
                      <ul
                        className="grid grid-cols-[repeat(auto-fill,minmax(10rem,1fr))] gap-2"
                        aria-label={typeLabel}
                      >
                        {devices.map((device) => (
                          <li
                            key={device.Name ?? device.Label}
                            className="border-border bg-card truncate rounded-md border px-3 py-2 text-sm"
                            title={device.Label || device.Name}
                          >
                            {device.Label || device.Name}
                          </li>
                        ))}
                      </ul>
                    </div>
                  )
                })
              )}
            </section>
          </div>
        </ScrollArea>
      </CardContent>
    </Card>
  )
}

export default ControllerDetails
