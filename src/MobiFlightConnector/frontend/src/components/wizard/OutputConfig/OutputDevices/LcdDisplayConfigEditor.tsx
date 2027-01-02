import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Switch } from "@/components/ui/switch"
import PlaceholderChip from "@/components/wizard/common/PlaceholderChip"
import {
  getPlaceholderCellClasses,
  getReferenceColorIndex,
  OWN_VALUE_PLACEHOLDER,
} from "@/components/wizard/common/placeholderColors"
import { configReferenceVariants } from "@/components/wizard/variants"
import { cn } from "@/lib/utils"
import { useConfigItemStateStore } from "@/stores/configItemStateStore"
import { useProjectStore } from "@/stores/projectStore"
import { ConfigReference, LcdDisplayConfig } from "@/types/config"
import { DeviceReference } from "@/types/controller"
import { IconArrowUpRight } from "@tabler/icons-react"
import { useRef, useState } from "react"
import { useTranslation } from "react-i18next"

export type LcdEditorView = "template" | "livepreview"

type LcdValue = {
  placeholder: string
  name: string
  // live value, shown for the own value which has no test value
  value: string
  colorIndex: number
  // position in configRefs, undefined for the own value
  refIndex?: number
  testValue?: string
}

// lets a drop target accept only placeholders, not any dragged text
const PLACEHOLDER_DRAG_TYPE = "application/x-mobiflight-placeholder"

// every line gets exactly `cols` characters, the grid exactly `rows` lines
const toGrid = (lines: string[], rows: number, cols: number) =>
  Array.from({ length: rows }, (_, row) =>
    (lines[row] ?? "").padEnd(cols).slice(0, cols),
  )

const getChar = (line: string, col: number) => line[col] ?? ""

const setChar = (line: string, col: number, char: string) =>
  line.slice(0, col) + char + line.slice(col + 1)

const fill = (line: string, from: number, to: number, char: string) =>
  line.slice(0, from) + char.repeat(to - from + 1) + line.slice(to + 1)

const isPlaceholderDrag = (e: React.DragEvent) =>
  e.dataTransfer.types.includes(PLACEHOLDER_DRAG_TYPE)

type LcdCellProps = {
  char: string
  color?: string
  isCaret: boolean
  isSelected: boolean
  isDropTarget: boolean
  onMouseDown: () => void
  onMouseEnter: () => void
  onDragOver: (e: React.DragEvent) => void
  onDragLeave: () => void
  onDrop: (e: React.DragEvent) => void
  testId: string
}

const LcdCell = ({
  char,
  color,
  isCaret,
  isSelected,
  isDropTarget,
  onMouseDown,
  onMouseEnter,
  onDragOver,
  onDragLeave,
  onDrop,
  testId,
}: LcdCellProps) => (
  <div className="flex bg-blue-600">
    <div
      data-testid={testId}
      className={cn(
        "font-lcd flex h-8 w-5 cursor-pointer items-center justify-center text-white select-none",
        color ? `border-b-4 ${color}` : "border-b-4 border-b-transparent",
        isCaret && "border-b-4 border-b-white/80",
        isSelected &&
          "border-b-4 border-b-white/10 bg-white/10 ring-2 ring-white/60",
        isDropTarget && "bg-white/20 ring-2 ring-white",
      )}
      onMouseDown={onMouseDown}
      onMouseEnter={onMouseEnter}
      onDragOver={onDragOver}
      onDragLeave={onDragLeave}
      onDrop={onDrop}
    >
      <span className="-mb-1.5 text-xl text-shadow-blue-400 text-shadow-md">
        {char}
      </span>
    </div>
  </div>
)

// shared column widths, so the header lines up with the rows
const VALUE_COLUMNS = {
  placeholder: "w-21 shrink-0",
  testValue: "w-30 shrink-0",
  action: "size-6 shrink-0",
}

type ValueRowProps = {
  value: LcdValue
  onPlace: () => void
  onTestValueChange?: (testValue: string) => void
  onOpenReferences?: () => void
}

const ValueRow = ({
  value,
  onPlace,
  onTestValueChange,
  onOpenReferences,
}: ValueRowProps) => {
  const { t } = useTranslation("wizard")
  // the display backend only uses the first character of a placeholder
  const char = value.placeholder.charAt(0)

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "c") {
      navigator.clipboard?.writeText(char)
      e.preventDefault()
    }
  }

  return (
    <div
      data-testid="lcd-value-row"
      className={`flex flex-row items-center gap-3 rounded-lg border py-2 pr-1.5 pl-3 ${configReferenceVariants["row"]}`}
    >
      <button
        type="button"
        draggable
        data-testid="lcd-value-placeholder"
        className="hover:bg-accent focus-visible:ring-ring flex grow cursor-grab flex-row items-center gap-3 rounded-md text-left text-sm font-medium outline-none focus-visible:ring-2 active:cursor-grabbing"
        onClick={onPlace}
        onKeyDown={handleKeyDown}
        onDragStart={(e) => {
          e.dataTransfer.setData(PLACEHOLDER_DRAG_TYPE, char)
          e.dataTransfer.setData("text/plain", char)
          e.dataTransfer.effectAllowed = "copy"
        }}
      >
        <span className={VALUE_COLUMNS.placeholder}>
          <PlaceholderChip
            placeholder={value.placeholder}
            colorIndex={value.colorIndex}
          />
        </span>
        <span className="grow truncate">{value.name}</span>
      </button>
      <div className={VALUE_COLUMNS.testValue}>
        <Input
          data-testid="lcd-value-test-value"
          aria-label={t("ConfigWizard.ConfigReferenceEditor.TestValueLabel")}
          // the own value has no test value, it shows the live value instead
          readOnly={!onTestValueChange}
          value={onTestValueChange ? (value.testValue ?? "") : value.value}
          onChange={(e) => onTestValueChange?.(e.target.value)}
        />
      </div>
      <div className={VALUE_COLUMNS.action}>
        {onOpenReferences && (
          <Button
            variant="ghost"
            size="icon"
            className="size-6"
            aria-label={t("ConfigWizard.ConfigReferences.EditButton")}
            onClick={onOpenReferences}
          >
            <IconArrowUpRight className="h-4 w-4" />
          </Button>
        )}
      </div>
    </div>
  )
}

export type LcdDisplayConfigEditorProps = {
  config: LcdDisplayConfig
  device?: DeviceReference
  configRefs: ConfigReference[]
  // the GUID of the config item, used to show its live value
  configId: string
  // the display text rendered by the backend, one string per row
  previewLines: string[] | null
  view: LcdEditorView
  onViewChange: (view: LcdEditorView) => void
  onChange: (config: LcdDisplayConfig) => void
  onConfigRefsChange?: (configRefs: ConfigReference[]) => void
  onOpenReferences?: () => void
}

export const LcdDisplayConfigEditor = ({
  config,
  device,
  configRefs,
  configId,
  previewLines,
  view,
  onViewChange,
  onChange,
  onConfigRefsChange,
  onOpenReferences,
}: LcdDisplayConfigEditorProps) => {
  const { t } = useTranslation("wizard")
  const rows = device?.Capabilities?.Rows ?? 2
  const cols = device?.Capabilities?.Columns ?? 16

  const [caret, setCaret] = useState({ row: 0, col: 0 })
  // column where a selection on the caret row started, null = nothing selected
  const [anchor, setAnchor] = useState<number | null>(null)
  const [dragStart, setDragStart] = useState<{
    row: number
    col: number
  } | null>(null)
  const [dropTarget, setDropTarget] = useState<{
    row: number
    col: number
  } | null>(null)
  const displayRef = useRef<HTMLDivElement>(null)

  const grid = toGrid(config.Lines ?? [], rows, cols)
  const shownGrid =
    view === "livepreview" && previewLines
      ? toGrid(previewLines, rows, cols)
      : grid

  const liveValues = useConfigItemStateStore((s) => s.values)
  const { project, activeConfigFileIndex } = useProjectStore()
  const configItems =
    project?.ConfigFiles[activeConfigFileIndex]?.ConfigItems ?? []

  const values: LcdValue[] = [
    {
      placeholder: OWN_VALUE_PLACEHOLDER,
      name: t("ConfigWizard.Device.LcdDisplay.Editor.ThisConfig"),
      value: liveValues[configId]?.Value ?? "",
      colorIndex: 0,
    },
    // the colour comes from the position before filtering, see getReferenceColorIndex
    ...configRefs
      .map((ref, index) => ({
        ref,
        refIndex: index,
        colorIndex: getReferenceColorIndex(index),
      }))
      .filter(({ ref }) => ref.Active)
      .map(({ ref, refIndex, colorIndex }) => ({
        placeholder: ref.Placeholder,
        name: configItems.find((c) => c.GUID === ref.Ref)?.Name ?? ref.Ref,
        value: liveValues[ref.Ref]?.Value ?? ref.TestValue,
        colorIndex,
        refIndex,
        testValue: ref.TestValue,
      })),
  ]
  const colorFor = (char: string) => {
    const value = values.find((v) => v.placeholder === char)
    return value ? getPlaceholderCellClasses(value.colorIndex) : undefined
  }

  const selection =
    anchor === null
      ? null
      : { from: Math.min(anchor, caret.col), to: Math.max(anchor, caret.col) }

  const updateLine = (row: number, line: string) => {
    const lines = grid.map((l, i) => (i === row ? line : l))
    onChange({ ...config, Lines: lines.map((l) => l.trimEnd()) })
  }

  const moveCaret = (row: number, col: number, keepSelection: boolean) => {
    const next = {
      row: Math.max(0, Math.min(rows - 1, row)),
      col: Math.max(0, Math.min(cols - 1, col)),
    }
    if (keepSelection && next.row === caret.row) setAnchor(anchor ?? caret.col)
    else setAnchor(null)
    setCaret(next)
  }

  const updateTestValue = (refIndex: number, testValue: string) =>
    onConfigRefsChange?.(
      configRefs.map((ref, i) =>
        i === refIndex ? { ...ref, TestValue: testValue } : ref,
      ),
    )

  // writes the character into the selection or into the caret cell
  const write = (char: string) => {
    if (selection) {
      updateLine(
        caret.row,
        fill(grid[caret.row], selection.from, selection.to, char),
      )
      moveCaret(caret.row, selection.to + 1, false)
    } else {
      updateLine(caret.row, setChar(grid[caret.row], caret.col, char))
      moveCaret(caret.row, caret.col + 1, false)
    }
  }

  // a drop into the selection fills it, anywhere else it sets one cell
  const dropAt = (row: number, col: number, char: string) => {
    if (!char) return
    const isInSelection =
      selection !== null &&
      row === caret.row &&
      col >= selection.from &&
      col <= selection.to
    if (isInSelection) {
      write(char)
    } else {
      updateLine(row, setChar(grid[row], col, char))
      moveCaret(row, col + 1, false)
    }
    displayRef.current?.focus()
  }

  // pasting a copied chip behaves like typing its character
  const handlePaste = (e: React.ClipboardEvent) => {
    const text = e.clipboardData.getData("text/plain")
    if (text.length !== 1) return
    e.preventDefault()
    write(text)
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    // typing into the test value fields must not change the display
    if (e.target instanceof HTMLInputElement) return

    const focusIsButton = e.target instanceof HTMLButtonElement
    const isButtonInteraction =
      focusIsButton && (e.code === "Space" || e.code === "Enter")
    if (isButtonInteraction) return

    const { row, col } = caret

    switch (e.key) {
      case "ArrowLeft":
        moveCaret(row, col - 1, e.shiftKey)
        break
      case "ArrowRight":
        moveCaret(row, col + 1, e.shiftKey)
        break
      case "ArrowUp":
        moveCaret(row - 1, col, false)
        break
      case "ArrowDown":
        moveCaret(row + 1, col, false)
        break
      case "Home":
        moveCaret(row, 0, e.shiftKey)
        break
      case "End":
        moveCaret(row, cols - 1, e.shiftKey)
        break
      case "Enter":
        moveCaret(row + 1, 0, false)
        break
      case "Backspace": {
        if (selection) {
          updateLine(row, fill(grid[row], selection.from, selection.to, " "))
          moveCaret(row, selection.from, false)
          break
        }

        const isLastColumnAndHasValue =
          col === cols - 1 && getChar(grid[row], col) !== " "
        const isFirstColumn = col === 0
        const stayOnCell = isLastColumnAndHasValue || isFirstColumn
        const target = stayOnCell ? col : col - 1

        moveCaret(row, target, false)
        updateLine(row, setChar(grid[row], target, " "))
        break
      }
      case "Delete":
        if (selection) {
          updateLine(row, fill(grid[row], selection.from, selection.to, " "))
          moveCaret(row, selection.from, false)
        } else {
          updateLine(row, setChar(grid[row], col, " "))
        }
        break
      case "Escape":
        if (!selection) break
        moveCaret(row, selection.from, false)
        setAnchor(null)
        break
      default:
        // a single printable character
        if (e.key.length === 1 && !e.ctrlKey && !e.metaKey) write(e.key)
        else return
    }
    e.preventDefault()
  }

  return (
    <div
      className="flex flex-col gap-4"
      data-testid="lcd-editor"
      onKeyDown={handleKeyDown}
    >
      <div className="flex flex-col gap-1">
        <Label>
          {t("ConfigWizard.Device.LcdDisplay.Editor.Content.Title")}
        </Label>
        <p className="text-muted-foreground text-sm">
          {t("ConfigWizard.Device.LcdDisplay.Editor.Content.Description")}
        </p>
      </div>
      <div className="flex flex-col items-center">
        <div className="relative w-fit rounded-2xl bg-linear-to-br from-green-700 via-green-800 to-green-900 p-6 drop-shadow-lg">
          <div className="bg-background absolute top-2 left-2 h-4 w-4 rounded-full border-3 border-amber-400"></div>
          <div className="bg-background absolute bottom-2 left-2 h-4 w-4 rounded-full border-3 border-amber-400"></div>
          <div className="bg-background absolute right-2 bottom-2 h-4 w-4 rounded-full border-3 border-amber-400"></div>
          <div className="bg-background absolute top-2 right-2 h-4 w-4 rounded-full border-3 border-amber-400"></div>
          <div className="w-fit rounded-md bg-linear-to-br from-gray-700 to-slate-900 to-15% p-4 drop-shadow-md drop-shadow-mist-900">
            <div
              ref={displayRef}
              role="textbox"
              aria-label={t(
                "ConfigWizard.Device.LcdDisplay.Editor.Content.Title",
              )}
              tabIndex={0}
              className="focus-visible:ring-ring inline-grid w-fit gap-0.5 rounded-md bg-blue-700 p-2 outline-none focus-visible:ring-2"
              style={{ gridTemplateColumns: `repeat(${cols}, auto)` }}
              onMouseUp={() => setDragStart(null)}
              onMouseLeave={() => setDragStart(null)}
              onPaste={handlePaste}
            >
              {shownGrid.map((line, row) =>
                Array.from(line).map((char, col) => (
                  <LcdCell
                    key={`${row}-${col}`}
                    testId={`lcd-cell-${row}-${col}`}
                    char={char}
                    color={colorFor(grid[row][col])}
                    isCaret={caret.row === row && caret.col === col}
                    isSelected={
                      caret.row === row &&
                      selection !== null &&
                      col >= selection.from &&
                      col <= selection.to
                    }
                    onMouseDown={() => {
                      moveCaret(row, col, false)
                      setDragStart({ row, col })
                    }}
                    onMouseEnter={() => {
                      if (dragStart?.row !== row) return
                      setAnchor(dragStart.col)
                      setCaret({ row, col })
                    }}
                    isDropTarget={
                      dropTarget?.row === row && dropTarget?.col === col
                    }
                    onDragOver={(e) => {
                      if (!isPlaceholderDrag(e)) return
                      e.preventDefault()
                      e.dataTransfer.dropEffect = "copy"
                      setDropTarget({ row, col })
                    }}
                    onDragLeave={() => setDropTarget(null)}
                    onDrop={(e) => {
                      if (!isPlaceholderDrag(e)) return
                      e.preventDefault()
                      setDropTarget(null)
                      dropAt(
                        row,
                        col,
                        e.dataTransfer.getData(PLACEHOLDER_DRAG_TYPE),
                      )
                    }}
                  />
                )),
              )}
            </div>
          </div>
        </div>
        <p className="text-muted-foreground mt-2 text-center text-sm">
          {t("ConfigWizard.Device.LcdDisplay.Editor.Placeholder.Description")}
        </p>
      </div>

      <div className="flex flex-col gap-2">
        <div className="flex flex-row items-center justify-end gap-2">
          <Switch
            id="lcd-editor-view"
            data-testid="lcd-editor-view"
            checked={view === "livepreview"}
            onCheckedChange={(checked) =>
              onViewChange(checked ? "livepreview" : "template")
            }
          />
          <Label htmlFor="lcd-editor-view">
            {t("ConfigWizard.Device.LcdDisplay.Editor.Visualization")}
          </Label>
        </div>
        {/* transparent border so the header lines up with the bordered rows */}
        <div className="flex flex-row items-center gap-3 border border-transparent py-1.5 pr-1.5 pl-3">
          <Label className={`text-xs ${VALUE_COLUMNS.placeholder}`}>
            {t("ConfigWizard.ConfigReferenceEditor.PlaceholderLabel")}
          </Label>
          <Label className="grow text-xs">
            {t("ConfigWizard.ConfigReferenceEditor.ConfigLabel")}
          </Label>
          <Label className={`text-xs ${VALUE_COLUMNS.testValue}`}>
            {t("ConfigWizard.ConfigReferenceEditor.TestValueLabel")}
          </Label>
          <span className={VALUE_COLUMNS.action} />
        </div>
        {values.map((value) => {
          const refIndex = value.refIndex
          return (
            <ValueRow
              key={value.placeholder}
              value={value}
              onPlace={() => {
                const char = value.placeholder.charAt(0)
                if (char) write(char)
              }}
              onTestValueChange={
                refIndex !== undefined && onConfigRefsChange
                  ? (testValue) => updateTestValue(refIndex, testValue)
                  : undefined
              }
              onOpenReferences={onOpenReferences}
            />
          )
        })}
        <p className="text-muted-foreground text-sm">
          {t("ConfigWizard.Device.LcdDisplay.Editor.AdditionalReferencesHint")}
        </p>
      </div>
    </div>
  )
}
