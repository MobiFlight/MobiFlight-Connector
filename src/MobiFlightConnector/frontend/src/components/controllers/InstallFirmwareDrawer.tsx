import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Drawer,
  DrawerContent,
  DrawerDescription,
  DrawerFooter,
  DrawerHeader,
  DrawerTitle,
} from "@/components/ui/drawer"
import { Label } from "@/components/ui/label"
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group"
import SectionHeadline from "@/components/wizard/common/SectionHeadline"
import { installFirmware } from "@/lib/controller"
import { useControllerStore } from "@/stores/controllerStore"
import { ReactNode, useState } from "react"
import { useTranslation } from "react-i18next"
import { useNavigate, useParams } from "react-router"

/** The device configuration without devices */
const BUILD_YOUR_OWN = "BuildYourOwn"

type OptionCardProps = {
  value: string
  title: string
  description?: ReactNode
}

/** A radio button shown as a card, so the whole card can be selected */
const OptionCard = ({ value, title, description }: OptionCardProps) => (
  <Label className="border-border hover:bg-muted/40 has-data-[state=checked]:border-primary has-data-[state=checked]:bg-primary/5 flex cursor-pointer flex-row items-start gap-3 rounded-md border p-3">
    <RadioGroupItem value={value} className="mt-0.5" />
    <span className="flex flex-col gap-1">
      <span className="font-semibold">{title}</span>
      {description && (
        <span className="text-muted-foreground flex flex-row items-center gap-2 text-xs font-normal">
          {description}
        </span>
      )}
    </span>
  </Label>
)

type InstallSectionProps = {
  title: string
  description: string
  children: ReactNode
}

const InstallSection = ({
  title,
  description,
  children,
}: InstallSectionProps) => (
  <section className="flex flex-col gap-3" aria-label={title}>
    <SectionHeadline title={title} description={description} />
    {children}
  </section>
)

/** Installs the firmware on the compatible microcontroller board of the route: the user selects the firmware and the device configuration */
const InstallFirmwareDrawer = () => {
  const { t } = useTranslation("controller-management")
  const navigate = useNavigate()
  const { serial } = useParams()
  const controller = useControllerStore((state) =>
    state.allControllers.find((c) => c.Serial === serial),
  )
  const firmwareOptions = controller?.FirmwareOptions ?? []
  const [selectedMobiFlightType, setSelectedMobiFlightType] = useState<string>()
  // the only firmware that fits needs no decision
  const mobiFlightType =
    selectedMobiFlightType ??
    (firmwareOptions.length === 1
      ? firmwareOptions[0].MobiFlightType
      : undefined)
  const firmware = firmwareOptions.find(
    (option) => option.MobiFlightType === mobiFlightType,
  )
  const deviceConfigs = firmware?.DeviceConfigs ?? []
  const [selectedDeviceConfig, setSelectedDeviceConfig] =
    useState(BUILD_YOUR_OWN)
  // another firmware has other predefined configurations
  const deviceConfig = deviceConfigs.some(
    (config) => config.File === selectedDeviceConfig,
  )
    ? selectedDeviceConfig
    : BUILD_YOUR_OWN

  const closeDrawer = () => navigate("..", { relative: "path", replace: true })

  const install = () => {
    if (!controller || !firmware) return
    installFirmware(
      controller.Serial,
      firmware.MobiFlightType,
      deviceConfig === BUILD_YOUR_OWN ? undefined : deviceConfig,
    )
    // the details show how the job goes
    closeDrawer()
  }

  return (
    <Drawer
      direction="right"
      open={true}
      onOpenChange={(open) => !open && closeDrawer()}
    >
      <DrawerContent
        data-testid="install-firmware-drawer"
        className="data-[vaul-drawer-direction=right]:w-1/2 data-[vaul-drawer-direction=right]:sm:max-w-xl"
      >
        <DrawerHeader>
          <DrawerTitle className="text-2xl">
            {t("ControllerManagement.Details.InstallFirmware")}
          </DrawerTitle>
          <DrawerDescription>
            {t("ControllerManagement.Install.Description", {
              port: controller?.Port,
              name: controller?.Name,
            })}
          </DrawerDescription>
        </DrawerHeader>
        <div className="flex grow flex-col gap-8 overflow-y-auto px-4 py-2">
          <InstallSection
            title={t("ControllerManagement.Install.Firmware.Title")}
            description={t("ControllerManagement.Install.Firmware.Description")}
          >
            {firmwareOptions.length === 0 ? (
              <p className="text-muted-foreground text-sm">
                {t("ControllerManagement.Install.Firmware.None")}
              </p>
            ) : (
              <RadioGroup
                value={mobiFlightType ?? ""}
                onValueChange={setSelectedMobiFlightType}
              >
                {firmwareOptions.map((option) => (
                  <OptionCard
                    key={option.MobiFlightType}
                    value={option.MobiFlightType}
                    title={option.FriendlyName}
                    description={
                      <>
                        {t("ControllerManagement.Install.Firmware.MobiFlight")}
                        <Badge variant="secondary">{option.Version}</Badge>
                      </>
                    }
                  />
                ))}
              </RadioGroup>
            )}
          </InstallSection>
          <InstallSection
            title={t("ControllerManagement.Install.DeviceConfiguration.Title")}
            description={t(
              "ControllerManagement.Install.DeviceConfiguration.Description",
            )}
          >
            <RadioGroup
              value={deviceConfig}
              onValueChange={setSelectedDeviceConfig}
            >
              <OptionCard
                value={BUILD_YOUR_OWN}
                title={t(
                  "ControllerManagement.Install.DeviceConfiguration.BuildYourOwn.Title",
                )}
                description={t(
                  "ControllerManagement.Install.DeviceConfiguration.BuildYourOwn.Hint",
                )}
              />
              {deviceConfigs.map((config) => (
                <OptionCard
                  key={config.File}
                  value={config.File}
                  title={config.Name}
                  description={config.Description}
                />
              ))}
            </RadioGroup>
          </InstallSection>
        </div>
        <DrawerFooter className="border-border flex-row items-center justify-between gap-4 border-t">
          <p className="text-muted-foreground text-sm">
            {firmware &&
              t("ControllerManagement.Install.Summary", {
                version: firmware.Version,
                name: firmware.FriendlyName,
                port: controller?.Port,
              })}
          </p>
          <div className="flex shrink-0 flex-row gap-2">
            <Button variant="outline" onClick={closeDrawer}>
              {t("Dialog.General.Cancel")}
            </Button>
            <Button disabled={!firmware} onClick={install}>
              {t("ControllerManagement.Install.Install")}
            </Button>
          </div>
        </DrawerFooter>
      </DrawerContent>
    </Drawer>
  )
}

export default InstallFirmwareDrawer
