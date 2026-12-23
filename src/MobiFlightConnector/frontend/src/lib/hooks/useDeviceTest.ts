import { toast } from "@/components/ui/ToastWrapper"
import messageExchange from "@/lib/messageExchange"
import { useExecutionStateStore } from "@/stores/executionStateStore"
import {
  CommandConfigContextMenu,
  CommandProjectToolbar,
} from "@/types/commands"
import { ConnectorValue, IConfigItem } from "@/types/config"
import { ConnectorValueType } from "@/types/connectorValue"
import { DeviceReference, OutputDeviceType } from "@/types/controller"
import { OutputDeviceConfigDefaults } from "@/types/defaults"
import { useCallback, useEffect, useRef, useState } from "react"
import { useTranslation } from "react-i18next"

const number = (value: number): ConnectorValue => ({
  type: ConnectorValueType.Float,
  Float64: value,
  String: null,
})

const text = (value: string): ConnectorValue => ({
  type: ConnectorValueType.String,
  Float64: 0,
  String: value,
})

/** A value per device type that shows clearly on the hardware whether the device works */
export const deviceTestValues: Record<OutputDeviceType, ConnectorValue> = {
  Output: number(255),
  LedModule: text("1234567890"),
  LcdDisplay: text("1234567890"),
  // the maximum of the default servo config
  Servo: number(255),
  // the test value of the default stepper config
  Stepper: number(500),
  ShiftRegister: number(1),
  CustomDevice: number(1),
}

/**
 * A temporary output config that drives one device of a controller with its test value.
 * A pin of an output shift register comes with its shift register; its label is the pin name.
 */
export const createDeviceTestItem = (
  controller: { Name: string; Serial: string },
  device: DeviceReference,
  shiftRegister?: DeviceReference,
): IConfigItem => {
  const type: OutputDeviceType = shiftRegister
    ? "ShiftRegister"
    : (device.Type as OutputDeviceType)
  const capabilities = device.Capabilities ?? {}

  const defaultConfig = OutputDeviceConfigDefaults.createByType(
    type,
    shiftRegister?.Name ?? device.Name,
    capabilities,
  )
  const deviceConfig = shiftRegister
    ? { ...defaultConfig, Pin: device.Label }
    : type === "CustomDevice"
      ? {
          ...defaultConfig,
          MessageType: capabilities.MessageTypes?.[0]?.Id ?? 0,
        }
      : type === "Output"
        ? // otherwise every value above 0 is full brightness
          { ...defaultConfig, PwmMode: !!capabilities.Pwm }
        : defaultConfig

  return {
    GUID: `device-test:${controller.Serial}:${device.Name}`,
    Type: "OutputConfigItem",
    Name: device.Label || device.Name,
    Active: true,
    Controller: { Name: controller.Name, Serial: controller.Serial },
    Device: deviceConfig,
    TestValue: deviceTestValues[type],
    Status: {},
  }
}

const publishTest = (action: "testStart" | "testStop", item: IConfigItem) =>
  messageExchange.publish({
    key: "CommandConfigContextMenu",
    payload: { action, item },
  } as CommandConfigContextMenu)

/**
 * Tests one output device of a controller at a time, with the test of the config wizard.
 * A running project is stopped first, because it would overwrite the test.
 * The test ends when the details close or show another controller.
 */
export const useDeviceTest = (serial: string | undefined) => {
  const { t } = useTranslation("controller-management")
  const [testedDevice, setTestedDevice] = useState<string | null>(null)
  const testItem = useRef<IConfigItem | null>(null)

  const stopTest = useCallback(() => {
    if (!testItem.current) return
    publishTest("testStop", testItem.current)
    testItem.current = null
    setTestedDevice(null)
  }, [])

  useEffect(() => stopTest, [serial, stopTest])

  const startTest = (deviceName: string, item: IConfigItem) => {
    const { isRunning, isTesting } = useExecutionStateStore.getState()
    if (isRunning || isTesting) {
      messageExchange.publish({
        key: "CommandProjectToolbar",
        payload: { action: "stop" },
      } as CommandProjectToolbar)
      toast({
        id: "device-test-stopped-project",
        title: t("ControllerManagement.Devices.Test.ProjectStopped.Title"),
        description: t(
          "ControllerManagement.Devices.Test.ProjectStopped.Description",
        ),
      })
    }
    // the backend turns off the device of a previous test by itself
    testItem.current = item
    setTestedDevice(deviceName)
    publishTest("testStart", item)
  }

  return { testedDevice, startTest, stopTest }
}
