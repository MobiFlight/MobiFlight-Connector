import {
  CustomDeviceConfig,
  FsuipcOffset,
  FsuipcSource,
  LcdDisplayConfig,
  LedModuleConfig,
  OutputConfig,
  OutputDeviceConfig,
  ProSimSource,
  NvanSource,
  ServoConfig,
  ShiftRegisterConfig,
  SimConnectSource,
  StepperConfig,
  VariableSource,
  XplaneSource,
} from "@/types/config"
import {
  DeviceCapability,
  OutputDeviceType,
  StepperProfilePreset,
} from "@/types/controller"

export const FsuipcDefaults = {
  createOffset: (): FsuipcOffset => ({
    OffsetType: 0,
    Offset: 0x66c0,
    Size: 1,
    Mask: 0xff,
    BcdMode: false,
  }),
}

export const SourceDefaults = {
  createSimConnectSource: (): SimConnectSource => ({
    Type: "SimConnectSource",
    SimConnectValue: {
      UUID: "",
      Value: "",
    },
  }),
  createXplaneSource: (): XplaneSource => ({
    Type: "XplaneSource",
    XplaneDataRef: {
      Path: "",
    },
  }),
  createProSimSource: (): ProSimSource => ({
    Type: "ProSimSource",
    ProSimDataRef: {
      Path: "",
    },
  }),
  createNvanSource: (): NvanSource => ({
    Type: "NvanSource",
    NvanDataRef: {
      Path: "",
    },
  }),
  createVariableSource: (): VariableSource => ({
    Type: "VariableSource",
    MobiFlightVariable: {
      Name: "",
      TYPE: "number",
      Expression: "",
      Number: 0,
      Text: "",
    },
  }),
  createFsuipcSource: (): FsuipcSource => ({
    Type: "FsuipcSource",
    FSUIPC: FsuipcDefaults.createOffset(),
  }),
}

export const OutputDeviceConfigDefaults = {
  createByType: (
    type: OutputDeviceType,
    name: string,
    capability?: DeviceCapability,
  ): OutputDeviceConfig => {
    switch (type) {
      case "Output":
        return OutputDeviceConfigDefaults.createOutputConfig(name)
      case "LedModule":
        return OutputDeviceConfigDefaults.createLedModuleConfig(name, capability!)
      case "LcdDisplay":
        return OutputDeviceConfigDefaults.createLcdDisplayConfig(
          name,
          capability,
        )
      case "Servo":
        return OutputDeviceConfigDefaults.createServoConfig(name)
      case "Stepper":
        return OutputDeviceConfigDefaults.createStepperConfig(name, capability!)
      case "CustomDevice":
        return OutputDeviceConfigDefaults.createCustomDeviceConfig(name)
      case "ShiftRegister":
        return OutputDeviceConfigDefaults.createShiftRegisterConfig(name)
      default:
        throw new Error(`Unsupported output device type: ${type}`)
    }
  },
  createOutputConfig: (name: string): OutputConfig => ({
    Type: "Output",
    Name: name,
    Brightness: 255,
    PwmMode: false,
    Pin: name,
  }),
  createShiftRegisterConfig: (name: string): ShiftRegisterConfig => ({
    Type: "ShiftRegister",
    Name: name,
    Address: name,
    Pin: "Output 0",
  }),
  createLedModuleConfig: (
    name: string,
    capability: DeviceCapability,
  ): LedModuleConfig => {
    const moduleSize = capability.Digits ?? 8
    const activeDigits = Array.from({ length: moduleSize }, (_, i) =>
      i.toString(),
    )
    return {
      Type: "LedModule",
      Name: name,
      DisplayLedAddress: name,
      DisplayLedModuleSize: moduleSize,
      DisplayLedPadding: false,
      DisplayLedPaddingChar: "0",
      DisplayLedDigits: activeDigits,
      DisplayLedDecimalPoints: [],
      DisplayLedReverseDigits: false,
      DisplayLedBrightnessReference: "",
    }
  },
  createLcdDisplayConfig: (
    name: string,
    capability?: DeviceCapability,
  ): LcdDisplayConfig => ({
    Type: "LcdDisplay",
    Name: name,
    Address: name,
    // a demo template so users see how static text and placeholders work,
    // single row displays only get the placeholder
    Lines: capability?.Rows === 1 ? ["$$$$"] : ["TEST", "$$$$"],
  }),
  // C# model has no defaults, values taken from legacy ServoPanel
  createServoConfig: (name: string): ServoConfig => ({
    Type: "Servo",
    Name: name,
    Address: name,
    Min: "0",
    Max: "255",
    MaxRotationPercent: "100",
  }),
  createStepperConfig: (
    name: string,
    capability: DeviceCapability,
  ): StepperConfig => {
    const stepperProfile = capability.Profile ?? ({} as StepperProfilePreset)
    return {
      Type: "Stepper",
      Name: name,
      Address: name,
      InputRev: 1000,
      OutputRev: stepperProfile.StepsPerRevolution,
      TestValue: 500,
      CompassMode: false,
      Acceleration: stepperProfile.Acceleration,
      Speed: stepperProfile.Speed,
    }
  },
  createCustomDeviceConfig: (name: string): CustomDeviceConfig => ({
    Type: "CustomDevice",
    Name: name,
    CustomName: name,
    CustomType: "",
    MessageType: 0,
    Value: "",
  }),
}
