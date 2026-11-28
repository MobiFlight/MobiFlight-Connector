import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { ConfigItemType } from "@/types/config"
import SectionHeadline from "@/components/wizard/common/SectionHeadline"
import WizardSection from "@/components/wizard/common/WizardSection"
import messageExchange from "@/lib/messageExchange"
import { cn } from "@/lib/utils"
import {
  ProSimDataRefDefinition,
  useProSimDataRefStore,
} from "@/stores/prosimDataRefStore"
import { useMemo, useState } from "react"
import { useTranslation } from "react-i18next"
import {
  comparePresets,
  presetRelevance,
  SearchablePreset,
  searchTerms,
} from "@/lib/presetSearch"
import { IconX } from "@tabler/icons-react"
import { VirtualPresetList } from "@/components/wizard/common/VirtualPresetList"

type ProSimPreset = SearchablePreset & {
  CanWrite: boolean
  CanRead: boolean
  DataType: string
  DataUnit: string
}

type ProSimPresetListItemProps = {
  preset: ProSimPreset
  isSelected: boolean
  setSelectedPreset: (preset: ProSimPreset | null) => void
}

const ProSimPresetListItem = ({
  preset,
  isSelected,
  setSelectedPreset,
}: ProSimPresetListItemProps) => {
  return (
    <div
      role="listitem"
      className={cn(
        "bg-accent/25 hover:bg-accent/50 border-background flex cursor-pointer flex-row justify-between gap-2 rounded-md border-2 px-2 pt-0.5 pb-1.5",
        isSelected && "bg-primary/20 border-primary border-2",
      )}
      onClick={() => setSelectedPreset(preset)}
    >
      <div className="flex w-2/3 flex-col">
        <div className="text-sm font-semibold">{preset.description}</div>
        <div className="text-muted-foreground truncate text-sm">
          {preset.code}
        </div>
      </div>
      <div className="flex w-1/3 flex-col">
        <div className="text-muted-foreground truncate text-right text-sm">
          {preset.DataType}
        </div>
        <div className="text-muted-foreground truncate text-right text-xs">
          {preset.DataUnit}
        </div>
      </div>
    </div>
  )
}

export type ProSimDataRefPanelProps = {
  mode: ConfigItemType
  selectedPath: string | null
  onPresetChange: (preset: ProSimDataRefDefinition) => void
}

const ProSimPresetListPanel = ({
  mode,
  selectedPath,
  onPresetChange,
}: ProSimDataRefPanelProps) => {
  const { t } = useTranslation("wizard")
  const { dataRefs } = useProSimDataRefStore()
  const { publish } = messageExchange
  const selectedPreset = selectedPath ? dataRefs[selectedPath] : null

  const [filter, setFilter] = useState({
    search: "",
  })

  // same default order as HubHop, sorted once and not on every render
  const validPresets = useMemo(() => {
    const data = Object.values(dataRefs)
      // first filter all irrelevant presets based on mode
      .filter((preset) => {
        if (mode === "InputConfigItem" && !preset.CanWrite) return false
        if (mode === "OutputConfigItem" && !preset.CanRead) return false
        return true
      })
      // then map to searchable preset format
      .map((preset) => {
        return {
          label: preset.Description,
          code: preset.Name,
          description: preset.Description,
          CanWrite: preset.CanWrite,
          CanRead: preset.CanRead,
          DataType: preset.DataType,
          DataUnit: preset.DataUnit,
        } as SearchablePreset & {
          CanWrite: boolean
          CanRead: boolean
          DataType: string
          DataUnit: string
        }
      })
    return [...data].sort(comparePresets)
  }, [mode, dataRefs])

  const presetsAvailable = validPresets.length > 0

  const terms = searchTerms(filter.search)
  // relevance per preset, computed once per render; empty while not searching
  const relevance = new Map(
    terms.length > 0
      ? validPresets.map((p) => [p, presetRelevance(p, terms)])
      : [],
  )

  const matchesSearch = (
    p: SearchablePreset & {
      CanWrite: boolean
      CanRead: boolean
      DataType: string
      DataUnit: string
    },
  ) => terms.length === 0 || (relevance.get(p) ?? 0) > 0

  const filteredPresets = validPresets.filter((p) => {
    return matchesSearch(p)
  })

  const refreshPresets = () => {
    publish({
      key: "CommandRefreshPresets",
      payload: {
        type: "prosim",
      },
    })
  }

  const setSelectedPreset = (preset: ProSimPreset | null) => {
    if (selectedPreset && preset) {
      onPresetChange({
        ...selectedPreset,
      })
    }
  }
  return (
    <WizardSection>
      <SectionHeadline
        title={t("ConfigWizard.Input.InputActions.Common.Preset.Title")}
        description={t(
          "ConfigWizard.Input.InputActions.Common.Preset.Description",
        )}
      />
      {presetsAvailable && (
        <div className="flex flex-col gap-1">
          <Input
            placeholder={t(
              "ConfigWizard.Input.InputActions.ProSimDataRef.FilterPresetsPlaceholder",
            )}
            value={filter.search}
            onChange={(e) =>
              setFilter((prev) => ({ ...prev, search: e.target.value }))
            }
          />
          <div className="flex flex-row items-center justify-between">
            <div role="status" className="px-2 py-2 text-sm">
              {t("ConfigWizard.Input.InputActions.Common.PresetsFound", {
                count: filteredPresets.length,
              })}
            </div>
            {filteredPresets.length > 0 && filter.search && (
              <Button
                size={"sm"}
                className="w-fit px-2 py-0"
                variant="ghost"
                onClick={() =>
                  setFilter({
                    search: "",
                  })
                }
              >
                <IconX />
                <span className="py-0 text-sm">
                  {t("Dialog.General.ResetFilters")}
                </span>
              </Button>
            )}
          </div>

          {filteredPresets.length > 0 ? (
            <div className="-mt-3 flex flex-col gap-2">
              <VirtualPresetList<ProSimPreset>
                presets={filteredPresets}
                selectedId={selectedPath}
                getPresetId={(preset) => preset.code!}
                setSelectedPreset={(preset) => setSelectedPreset(preset)}
                presetListItem={ProSimPresetListItem}
              />
            </div>
          ) : (
            <div className="text-muted-foreground text-sm">
              {t(
                "ConfigWizard.Input.InputActions.ProSimDataRef.FilterNoResults",
              )}
            </div>
          )}
        </div>
      )}
      {!presetsAvailable && (
        <div className="flex flex-col gap-2">
          <div className="text-muted-foreground text-sm">
            {t(
              "ConfigWizard.Input.InputActions.ProSimDataRef.NoPresetsAvailable",
            )}
          </div>
          <Button variant="outline" onClick={() => refreshPresets()}>
            {t("ConfigWizard.Input.InputActions.ProSimDataRef.RefreshPresets")}
          </Button>
        </div>
      )}
    </WizardSection>
  )
}
export default ProSimPresetListPanel
