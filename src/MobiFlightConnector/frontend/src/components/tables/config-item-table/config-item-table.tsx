import {
  ColumnDef,
  ColumnFiltersState,
  SortingState,
  VisibilityState,
  getCoreRowModel,
  getFacetedRowModel,
  getFacetedUniqueValues,
  getFilteredRowModel,
  getSortedRowModel,
  useReactTable,
} from "@tanstack/react-table"
import {
  useVirtualizer,
  defaultRangeExtractor,
  Range,
} from "@tanstack/react-virtual"

import { useCallback, useEffect, useMemo, useRef, useState } from "react"
import { DataTableToolbar } from "./data-table-toolbar"
import { IConfigItem } from "@/types"
import { Button } from "@/components/ui/button"
import { useAppMessage } from "@/lib/hooks/appMessage"
import messageExchange from "@/lib/messageExchange"
import { CommandAddConfigItem } from "@/types/commands"
import { useTranslation } from "react-i18next"
import ConfigItemTableHeader from "./items/ConfigItemTableHeader"
import ConfigItemTableBody from "./items/ConfigItemTableBody"
import ToolTip from "@/components/ToolTip"
import { IconX } from "@tabler/icons-react"
import { toast } from "@/components/ui/ToastWrapper"
import { useConfigItemDragContext } from "@/lib/hooks/useConfigItemDragContext"
import ConfigItemNoResultsDroppable from "./items/ConfigItemNoResultsDroppable"
import { useDroppable } from "@dnd-kit/react"
import { useErrorFallbackTest } from "@/lib/hooks/useErrorFallbackTest"
import { useLocation, useNavigate } from "react-router"
import { ConfigItemTableContext } from "./ConfigItemTableContext"
import { pointerIntersection } from "@dnd-kit/collision"
import { visibleTableBodyIntersection } from "@/lib/dnd-kit/visible-table-body-intersection"

import { useProjectStore } from "@/stores/projectStore"


interface DataTableProps<TData, TValue> {
  columns: ColumnDef<TData, TValue>[]
  data: TData[]
  dragItemId?: string // Add this prop to receive drag state from parent
}

export function ConfigItemTable<TValue>({
  columns,
  data,
  dragItemId,
}: DataTableProps<IConfigItem, TValue>) {
  "use no memo"

  const navigate = useNavigate()
  // this component is wrapped in an error boundary
  // so we can trigger errors for testing purposes here
  const { trigger } = useErrorFallbackTest()
  trigger("config-item-table")

  const [sorting, setSorting] = useState<SortingState>([])
  const [columnFilters, setColumnFilters] = useState<ColumnFiltersState>([])
  const [columnVisibility, setColumnVisibility] = useState<VisibilityState>({
    Type: false,
    ConfigType: false,
  })

  // eslint-disable-next-line react-hooks/incompatible-library
  const table = useReactTable({
    data,
    columns,
    onSortingChange: setSorting,
    onColumnFiltersChange: setColumnFilters,
    onColumnVisibilityChange: setColumnVisibility,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
    getFilteredRowModel: getFilteredRowModel(),
    getFacetedRowModel: getFacetedRowModel(),
    getFacetedUniqueValues: getFacetedUniqueValues(),
    getRowId: (row) => (row as IConfigItem).GUID, //required because row indexes will change
    state: {
      sorting,
      columnFilters,
      columnVisibility,
    },
    defaultColumn: {
      size: 10, //starting column size
      minSize: 1, //enforced during column resizing
      maxSize: 250, //enforced during column resizing
    },
  })

  const { ref: setTableBodyRef } = useDroppable({
    id: "config-item-table-body",
    data: { type: "table" },
    collisionDetector: visibleTableBodyIntersection,
  })

  const { ref: setTableHeaderRef } = useDroppable({
    id: "config-item-table-header",
    data: { type: "header" },
    collisionDetector : pointerIntersection,
  })
  const parentRef = useRef<HTMLDivElement>(null)
  const { rows } = table.getRowModel()
  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => parentRef.current,
    estimateSize: () => 48,
    overscan: 5,
    rangeExtractor: useCallback(
      (range: Range) => {
        const activeIndex = rows.findIndex((r) => r.id === dragItemId)
        const rendered = defaultRangeExtractor(range)
        if (activeIndex !== -1 && !rendered.includes(activeIndex)) {
          rendered.push(activeIndex)
        }
        return rendered
      },
      [rows, dragItemId],
    ),
  })
  const { publish } = messageExchange
  const tableRef = useRef<HTMLTableElement>(null)
  const tableBodyRef = useRef<HTMLTableSectionElement>(null)
  const previousData = useRef(data)
  const lastAction = useRef<"add" | "duplicate" | null>(null)
  const showInvisibleToastOnDialogClose = useRef<string | null>(null)
  const nameEditActions = useRef(new Map<string, () => void>())

  const handleDuplicate = useCallback(() => {
    lastAction.current = "duplicate"
  }, [])
  const registerNameEdit = useCallback(
    (itemId: string, editFn: (() => void) | null) => {
      if (editFn) {
        nameEditActions.current.set(itemId, editFn)
      } else {
        nameEditActions.current.delete(itemId)
      }
    },
    [],
  )
  const startNameEdit = useCallback((itemId: string) => {
    nameEditActions.current.get(itemId)?.()
  }, [])
  const contextValue = useMemo(
    () => ({ onDuplicate: handleDuplicate, registerNameEdit, startNameEdit }),
    [handleDuplicate, registerNameEdit, startNameEdit],
  )
  const { setTable, setTableContainerRef, dragState } =
    useConfigItemDragContext()
  // Register this table with the drag context
  useEffect(() => {
    setTable(table)

    // Clean up when component unmounts
    return () => setTable(null)
  }, [table, setTable])

  // We need this indirection just so that
  // we can store the ref in our Context correctly
  //
  // This way it is guaranteed that the ref
  // is set before we use it in the DragDropProvider
  const handleTableBodyRef = useCallback(
    (node: HTMLTableSectionElement | null) => {
      tableBodyRef.current = node
      if (node) {
        setTableBodyRef(node)
      }
    },
    [setTableBodyRef],
  )

  // The scroll container is the visible table area, the table body is taller
  const handleScrollContainerRef = useCallback(
    (node: HTMLDivElement | null) => {
      parentRef.current = node
      if (node) {
        setTableContainerRef(node)
      }
    },
    [setTableContainerRef],
  )

  // the useCallback hook is necessary so that playwright tests work correctly
  const handleProjectMessage = useCallback(() => {
    console.log("Project message received, resetting filters")
    table.resetColumnFilters()
  }, [table])

  useAppMessage("Project", handleProjectMessage)

  const { t } = useTranslation()

  const showNewConfigNotVisibleToast = useCallback(
    (lastGuid: string) =>
      toast({
        title: t("ConfigList.Notification.NewConfigNotVisible.Message"),
        description: t(
          "ConfigList.Notification.NewConfigNotVisible.Description",
        ),
        id: "reset-filter",
        button: {
          label: t("ConfigList.Notification.NewConfigNotVisible.Action"),
          onClick: () => {
            table.resetColumnFilters()
            setTimeout(() => {
              const row = table
                .getRowModel()
                .rows.find((r) => r.id === lastGuid)
              if (row) {
                const rowElement = tableRef.current?.querySelector(
                  `[dnd-itemid="${lastGuid}"]`,
                )
                rowElement?.scrollIntoView({
                  behavior: "smooth",
                  block: "center",
                })
                table.setRowSelection({ [row.id]: true })
              }
            }, 500)
          },
        },
      }),
    [t, table],
  )

  // hidden new configs get the toast once their wizard closes
  const location = useLocation()
  const isWizardOfNewConfigOpen = useRef(false)
  useEffect(() => {
    const pendingGuid = showInvisibleToastOnDialogClose.current
    if (pendingGuid == null) return

    const isShowingNewConfig = location.pathname.endsWith(`/${pendingGuid}`)
    if (isShowingNewConfig) {
      isWizardOfNewConfigOpen.current = true
      return
    }

    const wizardHasClosed = isWizardOfNewConfigOpen.current
    if (!wizardHasClosed) return

    isWizardOfNewConfigOpen.current = false
    showInvisibleToastOnDialogClose.current = null
    showNewConfigNotVisibleToast(pendingGuid)
  }, [location.pathname, showNewConfigNotVisibleToast])

  const hasActiveProfile = useProjectStore((state) => {
    const configFiles = state.project?.ConfigFiles

    return (
      configFiles != null &&
      state.activeConfigFileIndex >= 0 &&
      state.activeConfigFileIndex < configFiles.length
    )
  })

  useEffect(() => {
    const newItemWasCreatedOrDuplicated = lastAction.current !== null
    const listHasGrownByOneItem =
      data.length === previousData.current.length + 1
    const previousGuids = new Set(previousData.current.map((item) => item.GUID))
    previousData.current = data
    if (!newItemWasCreatedOrDuplicated || !listHasGrownByOneItem) {
      return
    }
    const newItem = data.find((item) => !previousGuids.has(item.GUID))
    if (!newItem) {
      return
    }

    lastAction.current = null

    const rowIndex = table
      .getRowModel()
      .rows.findIndex((r) => r.id === newItem.GUID)

    if (rowIndex !== -1) {
      virtualizer.scrollToIndex(rowIndex, {
        align: "center",
        behavior: "smooth",
      })
      table.setRowSelection({ [newItem.GUID]: true })
    } else {
      showInvisibleToastOnDialogClose.current = newItem.GUID
    }

    navigate(`/config/${newItem.GUID}`, {
      state: { editName: true },
    })
  }, [navigate, table, data, virtualizer])

  // new configs are inserted after the last selected config,
  // so they can be added next to related configs
  const getLastSelectedGuid = useCallback(() => {
    const selectedRows = table.getSelectedRowModel().rows
    return selectedRows[selectedRows.length - 1]?.original.GUID
  }, [table])

  const handleAddOutputConfig = useCallback(() => {
    lastAction.current = "add"
    publish({
      key: "CommandAddConfigItem",
      payload: {
        name: t("ConfigList.Actions.OutputConfigItem.DefaultName"),
        type: "OutputConfig",
        insertAfterGuid: getLastSelectedGuid(),
      },
    } as CommandAddConfigItem)
  }, [publish, t, getLastSelectedGuid])

  const handleAddInputConfig = useCallback(() => {
    lastAction.current = "add"
    publish({
      key: "CommandAddConfigItem",
      payload: {
        name: t("ConfigList.Actions.InputConfigItem.DefaultName"),
        type: "InputConfig",
        insertAfterGuid: getLastSelectedGuid(),
      },
    } as CommandAddConfigItem)
  }, [publish, t, getLastSelectedGuid])

  const deleteSelected = useCallback(() => {
    const selectedConfigs = table
      .getSelectedRowModel()
      .rows.map((row) => row.original as IConfigItem)

    if (selectedConfigs.length === 0) return
    publish({
      key: "CommandConfigBulkAction",
      payload: {
        action: "delete",
        items: selectedConfigs,
      },
    })
    table.setRowSelection({})
  }, [table, publish])

  const toggleSelected = useCallback(() => {
    const action = "toggle"
    const selectedConfigs = table.getSelectedRowModel().rows.map((row) => {
      return row.original as IConfigItem
    })
    if (selectedConfigs.length === 0) return

    publish({
      key: "CommandConfigBulkAction",
      payload: {
        action: action,
        items: selectedConfigs,
      },
    })
  }, [table, publish])

  const showTable = useMemo(() => {
    if (!(dragState?.ui.isDragging ?? false)) {
      return data.length > 0
    }

    return (
      table.getRowModel().rows?.length -
        (dragState?.items.draggedItems.length ?? 0) >
      0
    )
  }, [
    data.length,
    dragState?.items.draggedItems.length,
    dragState?.ui.isDragging,
    table,
  ])

  return (
    <ConfigItemTableContext.Provider value={contextValue}>
      <div
        className="flex grow flex-col gap-2 min-h-0 overflow-hidden px-2"
        data-testid="config-item-table"
      >
        <div className="flex grow flex-col gap-2 min-h-0 flex-1">
          <div className="p-1">
            <DataTableToolbar
              disabled={!showTable}
              table={table}
              items={data as IConfigItem[]}
              onDeleteSelected={deleteSelected}
              onToggleSelected={toggleSelected}
              onClearSelected={() => table.setRowSelection({})}
            />
          </div>
          {showTable ? (
            table.getRowModel().rows?.length ? (
              <div
                ref={handleScrollContainerRef}
                data-table-scroll-container
                className="border-primary relative flex flex-col min-h-0 max-h-full overflow-y-auto rounded-lg border"
              >
                <table ref={tableRef} className="w-full caption-bottom text-sm table-fixed">
                  <ConfigItemTableHeader
                    ref={setTableHeaderRef}
                    headerGroups={table.getHeaderGroups()}
                  />
                  <ConfigItemTableBody
                    ref={handleTableBodyRef}
                    table={table}
                    dragItemId={dragItemId}
                    virtualizer={virtualizer}
                    onDeleteSelected={deleteSelected}
                    onToggleSelected={toggleSelected}
                  />
                </table>
              </div>
            ) : (
              <div className="border-primary flex flex-col gap-2 rounded-lg border-2 border-solid pb-6">
                <div className="bg-primary mb-4 h-12"></div>
                <div className="text-center" role="alert">
                  {t("ConfigList.Table.NoResultsMatchingFilter")}
                </div>
                <div className="flex justify-center">
                  <ToolTip
                    content={t("ConfigList.Toolbar.Reset")}
                    className="z-1000 xl:hidden"
                  >
                    <Button
                      onClick={() => table.resetColumnFilters()}
                      variant={"ghost"}
                    >
                      <span className="flex">
                        {t("ConfigList.Toolbar.Reset")}
                      </span>
                      <IconX className="h-4 w-4 xl:ml-2" />
                    </Button>
                  </ToolTip>
                </div>
              </div>
            )
          ) : (
            <ConfigItemNoResultsDroppable />
          )}
          <div className="flex justify-start gap-2">
            <Button
              className="bg-pink-600 text-white hover:bg-pink-500 dark:bg-pink-900 dark:hover:bg-pink-700"
              onClick={handleAddOutputConfig}
              disabled={!hasActiveProfile}
            >
              {t("ConfigList.Actions.OutputConfigItem.Add")}
            </Button>
            <Button
              className="bg-teal-600 text-white hover:bg-teal-500 dark:bg-teal-900 dark:hover:bg-teal-700"
              onClick={handleAddInputConfig}
              disabled={!hasActiveProfile}
            >
              {t("ConfigList.Actions.InputConfigItem.Add")}
            </Button>
          </div>
        </div>
      </div>
    </ConfigItemTableContext.Provider>
  )
}
