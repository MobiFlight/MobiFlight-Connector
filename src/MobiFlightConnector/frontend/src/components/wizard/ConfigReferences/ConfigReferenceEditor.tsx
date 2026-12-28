import ComboBox from "@/components/ComboBox"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { ScrollArea } from "@/components/ui/scroll-area"
import { Switch } from "@/components/ui/switch"
import DrawerBreadcrumb from "@/components/wizard/common/DrawerTitle"
import { PlaceholderChipInput } from "@/components/wizard/common/PlaceholderChip"
import { getReferenceColorIndex } from "@/components/wizard/common/placeholderColors"
import SectionHeadline from "@/components/wizard/common/SectionHeadline"
import { configReferenceVariants } from "@/components/wizard/variants"
import { ConfigItemType, ConfigReference, IConfigItem } from "@/types/config"
import { HistoryAction } from "@/types/history"
import { IconPlus, IconTrash } from "@tabler/icons-react"
import { useTranslation } from "react-i18next"

export interface ConfigReferenceEditorProps {
  mode: ConfigItemType
  configName: string
  outputConfigs: IConfigItem[]
  configReferences: ConfigReference[]
  onConfigReferencesChange: (
    configReferences: ConfigReference[],
    actionLabel?: HistoryAction,
  ) => void
}

const SUGGESTED_PLACEHOLDERS = [
  "#",
  "!",
  "?",
  "@",
  "A",
  "B",
  "C",
  "D",
  "E",
  "F",
  "G",
  "H",
  "I",
  "J",
  "K",
  "L",
  "M",
]

// shared column widths, so the header lines up with the rows
const COLUMNS = {
  active: "w-11 shrink-0",
  placeholder: "w-21 shrink-0",
  testValue: "w-30 shrink-0",
  action: "size-6 shrink-0",
}

type ConfigReferenceItemRowProps = {
  configReference: ConfigReference
  outputConfigs: IConfigItem[]
  colorIndex: number
  onChange: (updated: ConfigReference, actionLabel?: HistoryAction) => void
  onDelete: () => void
}

const ConfigReferenceItemRow = ({
  configReference,
  outputConfigs,
  colorIndex,
  onChange,
  onDelete,
}: ConfigReferenceItemRowProps) => {
  const { t } = useTranslation("wizard")
  const selectedConfig = outputConfigs.find(
    (c) => c.GUID === configReference.Ref,
  )

  return (
    <div
      data-testid="config-reference-item-row"
      className={`flex flex-row items-center gap-3 rounded-lg border px-3 py-2 ${configReferenceVariants["row"]}`}
    >
      <div className={COLUMNS.active}>
        <Switch
          checked={configReference.Active}
          onCheckedChange={(checked) =>
            onChange(
              { ...configReference, Active: !!checked },
              checked
                ? "Dialog.History.Reference.Enabled"
                : "Dialog.History.Reference.Disabled",
            )
          }
        />
      </div>

      <ComboBox
        items={outputConfigs}
        selected={selectedConfig}
        getValue={(c) => c.GUID}
        getLabel={(c) => c.Name}
        isSelected={(c, s) => c.GUID === s?.GUID}
        setSelected={(c) =>
          onChange({ ...configReference, Ref: c?.GUID ?? "" })
        }
        placeholder={t("ConfigWizard.ConfigReferenceEditor.SelectConfig")}
        widthClass="flex-1"
      />

      <div className={COLUMNS.placeholder}>
        <PlaceholderChipInput
          data-testid="config-reference-placeholder"
          aria-label={t("ConfigWizard.ConfigReferenceEditor.PlaceholderLabel")}
          colorIndex={colorIndex}
          value={configReference.Placeholder}
          onChange={(e) =>
            onChange({ ...configReference, Placeholder: e.target.value })
          }
        />
      </div>

      <Input
        value={configReference.TestValue}
        onChange={(e) =>
          onChange({ ...configReference, TestValue: e.target.value })
        }
        placeholder={t("ConfigWizard.ConfigReferenceEditor.TestValueLabel")}
        className={COLUMNS.testValue}
      />

      <Button
        variant="ghost"
        size="icon"
        className={`text-destructive hover:text-destructive ${COLUMNS.action}`}
        onClick={onDelete}
      >
        <div className="sr-only">
          {t("ConfigWizard.ConfigReferenceEditor.DeleteConfigReference")}
        </div>
        <IconTrash className="h-4 w-4" />
      </Button>
    </div>
  )
}

const EMPTY_CONFIG_REFERENCE: ConfigReference = {
  Active: true,
  Ref: "",
  Placeholder: "",
  // same default as the C# ConfigRef
  TestValue: "1",
}

const ConfigReferenceEditor = ({
  mode,
  configName,
  outputConfigs,
  configReferences,
  onConfigReferencesChange,
}: ConfigReferenceEditorProps) => {
  const { t } = useTranslation("wizard")
  const handleChange = (
    index: number,
    updated: ConfigReference,
    actionLabel?: HistoryAction,
  ) => {
    onConfigReferencesChange(
      configReferences.map((c, i) => (i === index ? updated : c)),
      actionLabel ?? "Dialog.History.Reference.Changed",
    )
  }

  const handleDelete = (index: number) => {
    onConfigReferencesChange(
      configReferences.filter((_, i) => i !== index),
      "Dialog.History.Reference.Removed",
    )
  }

  const handleAdd = () => {
    const suggestedPlaceholder =
      SUGGESTED_PLACEHOLDERS[
        configReferences.length % SUGGESTED_PLACEHOLDERS.length
      ]
    onConfigReferencesChange(
      [
        ...configReferences,
        { ...EMPTY_CONFIG_REFERENCE, Placeholder: suggestedPlaceholder },
      ],
      "Dialog.History.Reference.Added",
    )
  }

  return (
    <div
      className="flex grow flex-col gap-4"
      data-testid="config-reference-editor"
    >
      <div className="flex flex-row justify-between gap-4">
        <SectionHeadline
          title={
            <DrawerBreadcrumb
              mode={mode}
              crumbs={[configName, t("ConfigWizard.ConfigReferences.Title")]}
            />
          }
          description={t("ConfigWizard.ConfigReferenceEditor.Description")}
        />
        <Button
          variant="default"
          className="self-end"
          onClick={handleAdd}
          size={"sm"}
        >
          <IconPlus className="h-4 w-4" />
          {t("ConfigWizard.ConfigReferenceEditor.AddConfigReference")}
        </Button>
      </div>

      {configReferences.length === 0 ? (
        <div className="text-muted-foreground rounded border p-4 text-center text-sm">
          {t("ConfigWizard.ConfigReferenceEditor.NoConfigReferences")}
        </div>
      ) : (
        <ScrollArea className="grow">
          <div className="flex flex-col gap-1">
            {/* transparent border and same padding so the header lines up with the rows */}
            <div
              data-testid="config-reference-header"
              className="flex flex-row items-center gap-3 border border-transparent px-3 py-1.5"
            >
              <Label className={`text-xs ${COLUMNS.active}`}>
                {t("ConfigWizard.ConfigReferenceEditor.Active")}
              </Label>
              <Label className="flex-1 text-xs">
                {t("ConfigWizard.ConfigReferenceEditor.ConfigLabel")}
              </Label>
              <Label className={`text-xs ${COLUMNS.placeholder}`}>
                {t("ConfigWizard.ConfigReferenceEditor.PlaceholderLabel")}
              </Label>
              <Label className={`text-xs ${COLUMNS.testValue}`}>
                {t("ConfigWizard.ConfigReferenceEditor.TestValueLabel")}
              </Label>
              <span className={COLUMNS.action} />
            </div>
            {configReferences.map((configReference, index) => (
              <ConfigReferenceItemRow
                key={index}
                configReference={configReference}
                outputConfigs={outputConfigs}
                colorIndex={getReferenceColorIndex(index)}
                onChange={(updated, actionLabel) =>
                  handleChange(index, updated, actionLabel)
                }
                onDelete={() => handleDelete(index)}
              />
            ))}
          </div>
        </ScrollArea>
      )}
    </div>
  )
}
export default ConfigReferenceEditor
