import { ConnectorValue } from "@/types/config"
import { ConnectorValueType } from "@/types/connectorValue"

export const toText = (value?: ConnectorValue) =>
  value?.type === ConnectorValueType.String
    ? (value.String ?? "")
    : String(value?.Float64 ?? "")

export const toConnectorValue = (text: string): ConnectorValue => {
  const number = Number(text)
  return text.trim() !== "" && !isNaN(number)
    ? { type: ConnectorValueType.Float, Float64: number, String: null }
    : { type: ConnectorValueType.String, Float64: 0, String: text }
}
