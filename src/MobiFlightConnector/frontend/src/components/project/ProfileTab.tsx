import { ConfigFile } from "@/types"
import { VariantProps } from "class-variance-authority"
import messageExchange from "@/lib/messageExchange"
import { CommandFileContextMenu } from "@/types/commands"
import { Button } from "@/components/ui/button"
import { buttonVariants } from "@/components/ui/variants"
import {
  CSSProperties,
  forwardRef,
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react"
import { cn } from "@/lib/utils"
import { InlineEditLabel, InlineEditLabelRef } from "../InlineEditLabel"
import { useDraggable, useDroppable } from "@dnd-kit/react"
import { DragDropManager, Feedback } from "@dnd-kit/dom"
import { RestrictToHorizontalAxis } from "@dnd-kit/abstract/modifiers"
import { RestrictToElement } from "@dnd-kit/dom/modifiers"
import ProfileTabContextMenu from "@/components/project/ProfileTab/ProfileTabContextMenu"
import {
  PROFILE_TAB_DRAG_TYPE,
  profileTabPointerIntersection,
} from "@/lib/dnd/profileTab"

export interface ProfileTabProps extends VariantProps<typeof buttonVariants> {
  file: ConfigFile
  index: number
  isLast?: boolean
  selectActiveFile: (index: number) => void
  resizeCallback?: () => void
  shiftX?: number
  isTabDragActive?: boolean
}

// The tab list that holds the dragged tab
const getTabArea = (operation: DragDropManager["dragOperation"]) =>
  operation.source?.element?.closest('[role="tablist"]') ?? null

export const ProfileTab = forwardRef<HTMLDivElement, ProfileTabProps>(
  (
    {
      file,
      index,
      isLast = false,
      variant,
      selectActiveFile: onSelectActiveFile,
      resizeCallback,
      shiftX = 0,
      isTabDragActive = false,
    }: ProfileTabProps,
    ref,
  ) => {
    const { publish } = messageExchange
    const inlineEditRef = useRef<InlineEditLabelRef>(null)
    const buttonRef = useRef<HTMLButtonElement>(null)

    const label = file.Label ?? file.FileName
    const [optimisticLabel, setOptimisticLabel] = useState(label)

    const isActiveTab = variant === "tabActive"

    useEffect(() => {
      setOptimisticLabel(label)
    }, [label])

    const onSave = (newLabel: string) => {
      setOptimisticLabel(newLabel)
      publish({
        key: "CommandFileContextMenu",
        payload: {
          action: "rename",
          index: index,
          file: {
            ...file,
            Label: newLabel,
          },
        },
      } as CommandFileContextMenu)
    }

    const groupHoverStyle =
      variant === "tabActive"
        ? "group-hover:bg-primary group-hover:text-primary-foreground"
        : "group-hover:bg-accent group-hover:text-accent-foreground"

    // this ensures correct text color
    // when we are in edit mode
    // but hover outside of the input field, e.g. the menu button
    const groupHoverInputStyle = "group-hover:text-foreground"

    // Target for config items and for profile tabs
    const { ref: droppableRef } = useDroppable({
      id: `file-button-${index}`,
      data: {
        type: `tab`,
        index: index,
        isLast: isLast,
      },
      collisionDetector: profileTabPointerIntersection,
    })

    // Only the label button starts a drag
    const { ref: draggableRef, handleRef } = useDraggable({
      id: `profile-tab-${index}`,
      type: PROFILE_TAB_DRAG_TYPE,
      data: {
        type: PROFILE_TAB_DRAG_TYPE,
        index: index,
        file: file,
      },
      // Replaces the provider's modifiers, tabs only move sideways
      // and stay inside the tab area
      modifiers: [
        RestrictToHorizontalAxis,
        RestrictToElement.configure({ element: getTabArea }),
      ],
      // No drop animation, avoids flying back to the old slot
      plugins: [Feedback.configure({ dropAnimation: null })],
    })

    const shiftStyle: CSSProperties = {
      transform: shiftX ? `translate3d(${shiftX}px, 0, 0)` : undefined,
      transition: isTabDragActive
        ? "transform 150ms cubic-bezier(0.25, 1, 0.5, 1)"
        : undefined,
    }

    const maxInputWidth = "max-w-60 xl:max-w-70 3xl:max-w-80"
    const labelClassName = `truncate transition-all duration-300 ease-in-out ${maxInputWidth}`

    const combinedRef = useCallback(
      (node: HTMLDivElement | null) => {
        droppableRef(node)
        draggableRef(node)
        if (typeof ref === "function") ref(node)
        else if (ref) ref.current = node
      },
      [ref, droppableRef, draggableRef],
    )

    const combinedButtonRef = useCallback(
      (node: HTMLButtonElement | null) => {
        buttonRef.current = node
        handleRef(node)
      },
      [handleRef],
    )

    useEffect(() => {
      const resizeObserver = new ResizeObserver(() => {
        resizeCallback?.()
      })

      const button = buttonRef.current
      if (button) {
        resizeObserver.observe(button)
      }

      return () => {
        if (button) {
          resizeObserver.unobserve(button)
        }
      }
    }, [resizeCallback])

    return (
      <div
        className="group flex flex-row justify-center border-b"
        style={shiftStyle}
        ref={combinedRef}
        role="tab"
        aria-selected={isActiveTab}
        title={optimisticLabel}
      >
        <Button
          ref={combinedButtonRef}
          variant={variant}
          value={optimisticLabel}
          className={cn(
            groupHoverStyle,
            "rounded-r-none rounded-b-none border-r-0",
            maxInputWidth,
          )}
          onClick={() => onSelectActiveFile(index)}
        >
          <InlineEditLabel
            labelClassName={labelClassName}
            inputClassName={groupHoverInputStyle}
            ref={inlineEditRef}
            value={optimisticLabel}
            onSave={onSave}
            disabled={!isActiveTab}
          />
        </Button>
        <ProfileTabContextMenu
          variant={variant}
          groupHoverStyle={groupHoverStyle}
          index={index}
          file={file}
          inlineEditRef={inlineEditRef}
        />
      </div>
    )
  },
)

ProfileTab.displayName = "ProfileTab"
