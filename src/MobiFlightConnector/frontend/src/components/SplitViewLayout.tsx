import ErrorFallback from "@/components/ErrorFallback"
import { ReactNode } from "react"
import { ErrorBoundary } from "react-error-boundary"

type SplitViewLayoutProps = {
  children: ReactNode
}

type RightProps = {
  children: ReactNode
  /** Identifies what is shown, so something else is shown again after an error */
  resetKey: string | number | undefined
}

/** Two halves next to each other, e.g. a list and the details of its selected item */
const SplitViewLayout = ({ children }: SplitViewLayoutProps) => (
  <div className="flex min-h-0 grow flex-row overflow-hidden">{children}</div>
)

const Left = ({ children }: SplitViewLayoutProps) => (
  <div className="flex w-1/2 flex-col overflow-hidden">{children}</div>
)

/** Stays empty without children, and slides them in when there are some */
const Right = ({ children, resetKey }: RightProps) => (
  <div className="border-border flex w-1/2 flex-col overflow-hidden border-l">
    {children && (
      <div className="animate-in slide-in-from-right flex min-h-0 grow flex-col duration-300">
        {/* an error on the right keeps the left working */}
        <ErrorBoundary FallbackComponent={ErrorFallback} resetKeys={[resetKey]}>
          {children}
        </ErrorBoundary>
      </div>
    )}
  </div>
)

SplitViewLayout.Left = Left
SplitViewLayout.Right = Right

export default SplitViewLayout
