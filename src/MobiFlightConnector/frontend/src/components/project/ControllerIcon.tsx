import IconArcaze from "@/components/icons/IconArcaze"
import IconBrandMobiFlightLogo from "@/components/icons/IconBrandMobiFlightLogo"
import { getControllerType } from "@/lib/controller"
import { cn } from "@/lib/utils"
import { Controller, ControllerBindingStatus } from "@/types/controller"
import {
  IconDeviceGamepad2,
  IconPiano,
  IconQuestionMark,
  IconUsb,
} from "@tabler/icons-react"
import { HtmlHTMLAttributes } from "react"
import { useTranslation } from "react-i18next"

export type ControllerIconProps = {
  controller: Partial<Controller>
  status?: ControllerBindingStatus
}

const ControllerIcons = {
  mobiflight: {
    generic: IconBrandMobiFlightLogo,
    official: {
      mega: "/controller/type/mobiflight-mega.png",
      micro: "/controller/type/mobiflight-micro.png",
      nano: "/controller/type/mobiflight-nano.png",
    },
    miniCockpit: {
      "miniCOCKPIT miniFCU": "/controller/minicockpit/minicockpit-logo.png",
    },
  },
  joystick: {
    generic: IconDeviceGamepad2,
    authentikit: {
      AuthentiKit: "/controller/authentikit/atk-orange-button-logo.png",
    },
    honeycomb: {
      "Alpha Flight Controls": "/controller/honeycomb/alpha-yoke.jpg",
      "Bravo Throttle Quadrant": "/controller/honeycomb/bravo-throttle.jpg",
    },
    moza: {
      "MOZA MGX1000 Instrument Panel": "/controller/moza/moza-mgx1000.jpg",
    },
    octavi: {
      Octavi: "/controller/octavi/octavi-logo-small.png",
    },
    thrustmaster: {
      "T.16000M": "/controller/thrustmaster/t16000m.jpg",
    },
    wingflex: {
      "FCU Cube": "/controller/wingflex/wingflex-logo-square.png",
      "WINGFLEX DAP500": "/controller/wingflex/wingflex-logo-square.png",
    },
    winwing: {
      "WINWING MCDU-32-CAPTAIN": "/controller/winwing/mcdu.jpg",
    },
  },
  midi: {
    generic: IconPiano,
  },
  arcaze: {
    generic: IconArcaze,
  },
  // Boards without MobiFlight firmware show the logo of their microcontroller board
  serialport: {
    generic: IconUsb,
    arduino: {
      "Arduino Mega 2560": "/controller/board/arduino.png",
      "Arduino Nano": "/controller/board/arduino.png",
      "Arduino Pro Micro": "/controller/board/arduino.png",
      "Arduino Uno": "/controller/board/arduino.png",
    },
    raspberryPi: {
      "Raspberry Pico": "/controller/board/raspberry-pi.png",
      "Raspberry Pico2": "/controller/board/raspberry-pi.png",
    },
  },
}

const FindControllerIcon = (controllerType: string, deviceName: string) => {
  const controllerTypeIcons =
    ControllerIcons[controllerType as keyof typeof ControllerIcons]

  if (!controllerTypeIcons) return IconQuestionMark

  const specificControllerIcon =
    Object.values(controllerTypeIcons)
      .flat()
      .find((c) => Object.keys(c).includes(deviceName)) ?? null

  if (specificControllerIcon) {
    return specificControllerIcon[
      deviceName as keyof typeof specificControllerIcon
    ]
  }

  // if we get here, then we didn't find a specific icon for the deviceName
  // let's try a generic one for the type
  return controllerTypeIcons["generic"]
}

const ControllerIcon = ({
  controller,
  status,
  className,
  ...props
}: HtmlHTMLAttributes<HTMLDivElement> & ControllerIconProps) => {
  const { t } = useTranslation()

  const controllerType = getControllerType(controller.Serial).toLowerCase()

  const usingController = controller.Serial != null && controller.Serial !== ""
  const deviceName = controller.Name
  const iconResult = FindControllerIcon(controllerType, deviceName ?? ":error:")
  // Handle component rendering
  const IconComponent = typeof iconResult !== "string" ? iconResult : null

  const variant = {
    Match: "bg-green-600",
    AutoBind: "bg-primary",
    Missing: "bg-background border-3 border-gray-400",
    RequiresManualBind: "bg-red-500",
  } as Record<ControllerBindingStatus, string>

  const titleStatus = t(`Project.BindingStatus.${status}`)

  return usingController ? (
    <div className="relative">
      <div
        data-testid="controller-icon"
        title={status ? `${deviceName} - ${titleStatus}` : deviceName}
        className={cn(
          `border-card bg-card shadow-foreground/20 flex h-10 w-10 items-center justify-center overflow-hidden rounded-full border-2 shadow-sm dark:shadow-none [&_svg]:h-full [&_svg]:w-full`,
          className,
        )}
        {...props}
      >
        {typeof iconResult === "string" ? (
          <img
            className="h-full w-full object-cover"
            src={iconResult}
            alt={`${controllerType} controller icon`}
          />
        ) : IconComponent ? (
          <IconComponent />
        ) : null}
      </div>
      {status && (
        <div
          className={cn(
            `bg-accent outline-background absolute right-0 bottom-0 h-3 w-3 rounded-full outline-3`,
            status && variant[status],
          )}
        ></div>
      )}
    </div>
  ) : null
}

export default ControllerIcon
