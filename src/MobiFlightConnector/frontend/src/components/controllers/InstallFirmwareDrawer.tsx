import IconBrandMobiFlightLogo from "@/components/icons/IconBrandMobiFlightLogo"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@/components/ui/collapsible"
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
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs"
import SectionHeadline from "@/components/wizard/common/SectionHeadline"
import { installFirmware } from "@/lib/controller"
import { useControllerStore } from "@/stores/controllerStore"
import {
  BoardPartnerLevel,
  DeviceConfigFile,
  FirmwareOption,
} from "@/types/controller"
import { IconChevronDown } from "@tabler/icons-react"
import { Fragment, ReactNode, useState } from "react"
import { useTranslation } from "react-i18next"
import { useNavigate, useParams } from "react-router"

/** The device configuration without devices */
const BUILD_YOUR_OWN = "BuildYourOwn"

/** The sources of firmware, in the order of their tabs */
const PARTNER_LEVELS: BoardPartnerLevel[] = ["Core", "Partner", "Community"]

type OptionCardProps = {
  value: string
  title: string
  description?: ReactNode
  /** Shown above the radio button, e.g. the picture of the board */
  picture?: ReactNode
  /** Called when the user clicks the card, not when the arrow keys select it */
  onClick?: () => void
}

/** A radio button shown as a card, so the whole card can be selected */
const OptionCard = ({
  value,
  title,
  description,
  picture,
  onClick,
}: OptionCardProps) => (
  <Label
    onClick={onClick}
    className="border-border hover:bg-muted/40 has-data-[state=checked]:border-primary has-data-[state=checked]:bg-primary/5 flex cursor-pointer flex-col gap-3 rounded-md border p-3"
  >
    {picture}
    <span className="flex flex-row items-start gap-3">
      <RadioGroupItem value={value} className="mt-0.5" />
      <span className="flex flex-col gap-1">
        <span className="font-semibold">{title}</span>
        {description && (
          <span className="text-muted-foreground flex flex-row items-center gap-2 text-xs font-normal">
            {description}
          </span>
        )}
      </span>
    </span>
  </Label>
)

/** A small headline inside a list of options */
const OptionsHeadline = ({ children }: { children: ReactNode }) => (
  <h4 className="text-muted-foreground col-span-full mt-2 text-sm font-semibold">
    {children}
  </h4>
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
  const getFirmwareOptions = (partnerLevel: BoardPartnerLevel) =>
    firmwareOptions.filter((option) => option.PartnerLevel === partnerLevel)
  // only the sources that have firmware for this board get a tab
  const partnerLevels = PARTNER_LEVELS.filter(
    (partnerLevel) => getFirmwareOptions(partnerLevel).length > 0,
  )
  const [selectedPartnerLevel, setSelectedPartnerLevel] =
    useState<BoardPartnerLevel>()
  const partnerLevel = selectedPartnerLevel ?? partnerLevels[0]
  const [selectedMobiFlightType, setSelectedMobiFlightType] = useState<string>()
  // the only firmware that fits needs no decision
  const mobiFlightType =
    selectedMobiFlightType ??
    (firmwareOptions.length === 1
      ? firmwareOptions[0].MobiFlightType
      : undefined)
  // after the user picks a firmware, only that one is shown
  const [isFirmwareListOpen, setIsFirmwareListOpen] = useState(true)
  const firmware = firmwareOptions.find(
    (option) => option.MobiFlightType === mobiFlightType,
  )
  const isFirmwareListCollapsed = !!firmware && !isFirmwareListOpen
  const deviceConfigs = firmware?.DeviceConfigs ?? []
  const featuredDeviceConfigs = deviceConfigs.filter(
    (config) => config.Featured,
  )
  const moreDeviceConfigs = deviceConfigs.filter((config) => !config.Featured)
  const [isMoreOpen, setIsMoreOpen] = useState(false)
  const [selectedDeviceConfig, setSelectedDeviceConfig] =
    useState(BUILD_YOUR_OWN)
  // another firmware has other predefined configurations
  const deviceConfig = deviceConfigs.find(
    (config) => config.File === selectedDeviceConfig,
  )

  const toFirmwareCard = (option: FirmwareOption) => (
    <OptionCard
      key={option.MobiFlightType}
      value={option.MobiFlightType}
      title={option.MobiFlightType}
      onClick={() => {
        setSelectedMobiFlightType(option.MobiFlightType)
        setIsFirmwareListOpen(false)
      }}
      description={
        <>
          {option.FriendlyName}
          <Badge variant="secondary">{option.Version}</Badge>
        </>
      }
      picture={
        option.ImageUrl ? (
          <img
            src={option.ImageUrl}
            alt={option.FriendlyName}
            className="bg-muted aspect-video w-full rounded-sm object-contain p-2"
          />
        ) : (
          // placeholder until the board has a picture of its own
          <span
            role="img"
            aria-label={option.FriendlyName}
            className="bg-muted flex aspect-video w-full items-center justify-center rounded-sm p-2"
          >
            <IconBrandMobiFlightLogo className="h-full w-auto" />
          </span>
        )
      }
    />
  )

  const renderFirmwareOptions = (partnerLevel: BoardPartnerLevel) => {
    const options = getFirmwareOptions(partnerLevel).filter(
      (option) => !isFirmwareListCollapsed || option === firmware,
    )
    // partners are grouped by their brand
    const projects =
      partnerLevel === "Partner"
        ? [...new Set(options.map((option) => option.Community?.Project))]
        : [undefined]
    return (
      <RadioGroup
        value={mobiFlightType ?? ""}
        onValueChange={setSelectedMobiFlightType}
        className="grid-cols-2 gap-3"
      >
        {partnerLevel !== "Core" && (
          <p className="text-muted-foreground col-span-full text-sm">
            {t(`ControllerManagement.Install.Firmware.${partnerLevel}.Intro`)}
          </p>
        )}
        {projects.map((project) => (
          <Fragment key={project ?? ""}>
            {project && <OptionsHeadline>{project}</OptionsHeadline>}
            {options
              .filter(
                (option) =>
                  partnerLevel !== "Partner" ||
                  option.Community?.Project === project,
              )
              .map(toFirmwareCard)}
          </Fragment>
        ))}
        {isFirmwareListCollapsed && firmwareOptions.length > 1 && (
          <Button
            variant="outline"
            className="col-start-1 justify-self-start"
            onClick={() => setIsFirmwareListOpen(true)}
          >
            {t("ControllerManagement.Install.Firmware.Change")}
          </Button>
        )}
      </RadioGroup>
    )
  }

  const toOptionCard = (config: DeviceConfigFile) => (
    <OptionCard
      key={config.File}
      value={config.File}
      title={config.Name}
      description={config.Description}
    />
  )

  const closeDrawer = () => navigate("..", { relative: "path", replace: true })

  const install = () => {
    if (!controller || !firmware) return
    installFirmware(
      controller.Serial,
      firmware.MobiFlightType,
      deviceConfig?.File,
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
            {partnerLevels.length === 0 ? (
              <p className="text-muted-foreground text-sm">
                {t("ControllerManagement.Install.Firmware.None")}
              </p>
            ) : partnerLevels.length === 1 ? (
              renderFirmwareOptions(partnerLevel)
            ) : (
              <Tabs
                value={partnerLevel}
                onValueChange={(value) =>
                  setSelectedPartnerLevel(value as BoardPartnerLevel)
                }
              >
                <TabsList>
                  {partnerLevels.map((level) => (
                    <TabsTrigger
                      key={level}
                      value={level}
                      disabled={isFirmwareListCollapsed}
                      className="gap-1"
                    >
                      {level === "Core"
                        ? t("ControllerManagement.Install.Firmware.MobiFlight")
                        : t(
                            `ControllerManagement.Install.Firmware.${level}.Title`,
                          )}
                      <span className="text-muted-foreground text-xs">
                        {getFirmwareOptions(level).length}
                      </span>
                    </TabsTrigger>
                  ))}
                </TabsList>
                {partnerLevels.map((level) => (
                  <TabsContent key={level} value={level}>
                    {renderFirmwareOptions(level)}
                  </TabsContent>
                ))}
              </Tabs>
            )}
          </InstallSection>
          {deviceConfigs.length > 0 && (
            <InstallSection
              title={t(
                "ControllerManagement.Install.DeviceConfiguration.Title",
              )}
              description={t(
                "ControllerManagement.Install.DeviceConfiguration.Description",
              )}
            >
              <RadioGroup
                value={deviceConfig?.File ?? BUILD_YOUR_OWN}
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
                <OptionsHeadline>
                  {t(
                    "ControllerManagement.Install.DeviceConfiguration.Predefined",
                  )}
                </OptionsHeadline>
                {featuredDeviceConfigs.map(toOptionCard)}
                {moreDeviceConfigs.length > 0 && (
                  <Collapsible
                    open={isMoreOpen}
                    onOpenChange={setIsMoreOpen}
                    className="flex flex-col gap-2"
                  >
                    <CollapsibleTrigger asChild>
                      <Button variant="ghost" size="sm" className="self-start">
                        {t(
                          "ControllerManagement.Install.DeviceConfiguration.More",
                          { number: moreDeviceConfigs.length },
                        )}
                        <IconChevronDown
                          className={isMoreOpen ? "rotate-180" : undefined}
                          aria-hidden
                        />
                      </Button>
                    </CollapsibleTrigger>
                    <CollapsibleContent className="flex flex-col gap-2">
                      {moreDeviceConfigs.map(toOptionCard)}
                    </CollapsibleContent>
                  </Collapsible>
                )}
              </RadioGroup>
            </InstallSection>
          )}
        </div>
        <DrawerFooter className="border-border flex-row items-center justify-between gap-4 border-t">
          <p className="text-muted-foreground text-sm">
            {firmware &&
              (deviceConfig
                ? t(
                    "ControllerManagement.Install.Summary.WithDeviceConfiguration",
                    {
                      firmware: firmware.MobiFlightType,
                      version: firmware.Version,
                      name: firmware.FriendlyName,
                      port: controller?.Port,
                      deviceConfig: deviceConfig.Name,
                    },
                  )
                : t("ControllerManagement.Install.Summary.Firmware", {
                    firmware: firmware.MobiFlightType,
                    version: firmware.Version,
                    name: firmware.FriendlyName,
                    port: controller?.Port,
                  }))}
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
