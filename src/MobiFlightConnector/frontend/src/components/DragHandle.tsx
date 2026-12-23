import { IconGripVertical } from "@tabler/icons-react"

const DragHandle = () => {
  return (
    <div
      role="button"
      className="cursor-move px-1 text-gray-500 opacity-10 transition-opacity delay-100 ease-in group-hover/row:opacity-100 group-hover/row:delay-100 group-hover/row:ease-out dark:text-gray-300"
    >
      <IconGripVertical className="stroke-2" />
    </div>
  )
}
export default DragHandle
