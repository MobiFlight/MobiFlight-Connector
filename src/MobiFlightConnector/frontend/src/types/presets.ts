import {
  MsfsInputAction,
  NvanInputAction,
  NvanSource,
  ProSimInputAction,
  ProSimSource,
  SimConnectSource,
  XplaneInputAction,
  XplaneSource,
} from "@/types/config"
import type {
  MsfsPresetAdapter,
  NvanInputPresetAdapter,
  NvanOutputPresetAdapter,
  ProSimInputPresetAdapter,
  ProSimOutputPresetAdapter,
  XplaneInputPresetAdapter,
  XplaneOutputPresetAdapter,
} from "@/types/preset"

export const msfsInputActionAdapter: MsfsPresetAdapter<MsfsInputAction> = {
  mode: "InputConfigItem",
  getPresetId: (action) => action.PresetId,
  getCode: (action) => action.Command,
  withPreset: (action, preset) =>
    ({
      ...action,
      PresetId: preset?.id ?? null,
      Command: preset?.code ?? null,
    }) as MsfsInputAction,
  withCode: (action, code) => ({ ...action, Command: code, PresetId: "" }),
}

export const msfsSourceAdapter: MsfsPresetAdapter<SimConnectSource> = {
  mode: "OutputConfigItem",
  getPresetId: (source) => source.SimConnectValue?.UUID,
  getCode: (source) => source.SimConnectValue?.Value,
  // SimConnectValue is spread, so properties like VarType are kept.
  withPreset: (source, preset) =>
    ({
      ...source,
      SimConnectValue: {
        ...source.SimConnectValue,
        UUID: preset?.id ?? null,
        Value: preset?.code ?? null,
      },
    }) as SimConnectSource,
  withCode: (source, code) => ({
    ...source,
    SimConnectValue: { ...source.SimConnectValue, Value: code, UUID: "" },
  }),
}

export const xplaneInputActionAdapter: XplaneInputPresetAdapter<XplaneInputAction> =
  {
    mode: "InputConfigItem",
    getPresetId: (action) => action.Path,
    getCode: (action) => action.Path,
    getCodeType: (action) => action.InputType,
    getValue: (action) => action.Expression,
    withPreset: (action, preset) =>
      ({
        ...action,
        Path: preset?.code ?? null,
        InputType: preset?.codeType ?? null,
      }) as XplaneInputAction,
    withCode: (action, code) => ({ ...action, Path: code }),
    withCodeType: (action, codeType) => ({ ...action, InputType: codeType }),
    withValue: (action, value) => ({ ...action, Expression: value }),
  }

export const xplaneSourceAdapter: XplaneOutputPresetAdapter<XplaneSource> = {
  mode: "OutputConfigItem",
  getPresetId: (source) => source.XplaneDataRef.Path,
  getCode: (source) => source.XplaneDataRef.Path,
  getCodeType: () => "DataRef",
  withPreset: (source, preset) =>
    ({
      ...source,
      XplaneDataRef: {
        ...source.XplaneDataRef,
        Path: preset?.code ?? null,
      },
    }) as XplaneSource,
  withCode: (source, code) => ({
    ...source,
    XplaneDataRef: { ...source.XplaneDataRef, Path: code },
  }),
}

export const proSimInputActionAdapter: ProSimInputPresetAdapter<ProSimInputAction> =
  {
    mode: "InputConfigItem",
    getPresetId: (action) => action.Path,
    getCode: (action) => action.Path,
    getValue: (action) => action.Expression,
    withPreset: (action, preset) =>
      ({
        ...action,
        Path: preset?.Name ?? null,
      }) as ProSimInputAction,
    withCode: (action, code) => ({ ...action, Path: code }),
    withValue: (action, value) => ({ ...action, Expression: value }),
  }

export const proSimSourceAdapter: ProSimOutputPresetAdapter<ProSimSource> = {
  mode: "OutputConfigItem",
  getPresetId: (source) => source.ProSimDataRef.Path,
  getCode: (source) => source.ProSimDataRef.Path,
  withPreset: (source, preset) =>
    ({
      ...source,
      ProSimDataRef: {
        Path: preset?.Name ?? "",
      },
    }) as ProSimSource,
  withCode: (source, code) => ({
    ...source,
    ProSimDataRef: { ...source.ProSimDataRef, Path: code },
  }),
}


export const nvanInputActionAdapter: NvanInputPresetAdapter<NvanInputAction> =
  {
    mode: "InputConfigItem",
    getPresetId: (action) => action.Path,
    getCode: (action) => action.Path,
    getValue: (action) => action.Expression,
    withPreset: (action, preset) =>
      ({
        ...action,
        Path: preset?.Name ?? null,
      }) as NvanInputAction,
    withCode: (action, code) => ({ ...action, Path: code }),
    withValue: (action, value) => ({ ...action, Expression: value }),
  }

export const nvanSourceAdapter: NvanOutputPresetAdapter<NvanSource> = {
  mode: "OutputConfigItem",
  getPresetId: (source) => source.NvanDataRef.Path,
  getCode: (source) => source.NvanDataRef.Path,
  withPreset: (source, preset) =>
    ({
      ...source,
      NvanDataRef: {
        Path: preset?.Name ?? "",
      },
    }) as NvanSource,
  withCode: (source, code) => ({
    ...source,
    NvanDataRef: { ...source.NvanDataRef, Path: code },
  }),
}
