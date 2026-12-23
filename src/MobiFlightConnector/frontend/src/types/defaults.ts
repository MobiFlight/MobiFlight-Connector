import {
  CustomDeviceConfig,
  FsuipcOffset,
  FsuipcSource,
  LcdDisplayConfig,
  LedModuleConfig,
  OutputConfig,
  OutputDeviceConfig,
  ProSimSource,
  ServoConfig,
  ShiftRegisterConfig,
  SimConnectSource,
  StepperConfig,
  VariableSource,
  XplaneSource,
} from "@/types/config"
import {
  CustomDeviceDefinition,
  DeviceCapability,
  FirmwareDevice,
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

/** The devices of a device configuration as the firmware stores them, not the devices of a config item */
export const FirmwareDeviceDefaults = {
  createByType: (
    type: FirmwareDevice["Type"],
    name: string,
    pins: string[],
  ): FirmwareDevice => {
    switch (type) {
      case "Button":
        return FirmwareDeviceDefaults.createButton(name, pins)
      case "Output":
        return FirmwareDeviceDefaults.createOutput(name, pins)
      case "Encoder":
        return FirmwareDeviceDefaults.createEncoder(name, pins)
      case "AnalogInput":
        return FirmwareDeviceDefaults.createAnalogInput(name, pins)
      case "Servo":
        return FirmwareDeviceDefaults.createServo(name, pins)
      case "ShiftRegister":
        return FirmwareDeviceDefaults.createShiftRegister(name, pins)
      case "InputShiftRegister":
        return FirmwareDeviceDefaults.createInputShiftRegister(name, pins)
      case "LedModule":
        return FirmwareDeviceDefaults.createLedModule(name, pins)
      case "Stepper":
        return FirmwareDeviceDefaults.createStepper(name, pins)
      case "LcdDisplay":
        return FirmwareDeviceDefaults.createLcdDisplay(name)
      case "InputMultiplexer":
        return FirmwareDeviceDefaults.createInputMultiplexer(name, pins)
      default:
        throw new Error(`Unsupported firmware device type: ${type}`)
    }
  },
  createButton: (name: string, [pin]: string[]): FirmwareDevice => ({
    Type: "Button",
    Name: name,
    Pin: pin,
  }),
  createOutput: (name: string, [pin]: string[]): FirmwareDevice => ({
    Type: "Output",
    Name: name,
    Pin: pin,
  }),
  createEncoder: (
    name: string,
    [leftPin, rightPin]: string[],
  ): FirmwareDevice => ({
    Type: "Encoder",
    Name: name,
    PinLeft: leftPin,
    PinRight: rightPin,
    EncoderType: "0",
  }),
  createAnalogInput: (name: string, [pin]: string[]): FirmwareDevice => ({
    Type: "AnalogInput",
    Name: name,
    Pin: pin,
    Sensitivity: "5",
  }),
  createServo: (name: string, [pin]: string[]): FirmwareDevice => ({
    Type: "Servo",
    Name: name,
    DataPin: pin,
  }),
  createShiftRegister: (
    name: string,
    [dataPin, clockPin, latchPin]: string[],
  ): FirmwareDevice => ({
    Type: "ShiftRegister",
    Name: name,
    LatchPin: latchPin,
    ClockPin: clockPin,
    DataPin: dataPin,
    NumModules: "1",
  }),
  createInputShiftRegister: (
    name: string,
    [dataPin, clockPin, latchPin]: string[],
  ): FirmwareDevice => ({
    Type: "InputShiftRegister",
    Name: name,
    LatchPin: latchPin,
    ClockPin: clockPin,
    DataPin: dataPin,
    NumModules: "1",
  }),
  createLedModule: (
    name: string,
    [dinPin, clsPin, clkPin]: string[],
  ): FirmwareDevice => ({
    Type: "LedModule",
    Name: name,
    ModelType: "0",
    DinPin: dinPin,
    ClsPin: clsPin,
    ClkPin: clkPin,
    Brightness: 15,
    NumModules: "1",
  }),
  /** Starts with the recommended preset: 28BYJ, half-step mode */
  createStepper: (
    name: string,
    [pin1, pin2, pin3, pin4]: string[],
  ): FirmwareDevice => ({
    Type: "Stepper",
    Name: name,
    Pin1: pin1,
    Pin2: pin2,
    Pin3: pin3,
    Pin4: pin4,
    BtnPin: "0",
    Mode: 1,
    Backlash: 6,
    Deactivate: false,
    Profile: 1,
  }),
  createLcdDisplay: (name: string): FirmwareDevice => ({
    Type: "LcdDisplay",
    Name: name,
    Address: 0x27,
    Cols: 16,
    Lines: 2,
  }),
  /** The first 4 pins are the select pins, the last one is the data pin */
  createInputMultiplexer: (name: string, pins: string[]): FirmwareDevice => ({
    Type: "InputMultiplexer",
    Name: name,
    DataPin: pins[4],
    NumBytes: "2",
    Selector: { PinSx: pins.slice(0, 4) },
  }),
  createCustomDevice: (
    name: string,
    definition: CustomDeviceDefinition,
    pins: string[],
  ): FirmwareDevice => ({
    Type: "CustomDevice",
    Name: name,
    CustomType: definition.Info.Type,
    ConfiguredPins: pins,
    Config: definition.Config.Custom?.Enabled
      ? definition.Config.Custom.Value
      : "",
  }),
}
