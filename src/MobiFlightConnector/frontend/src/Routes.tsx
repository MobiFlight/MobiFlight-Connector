import App from "@/App"
import AuthLogin from "@/components/auth/AuthLogin"
import AuthLogout from "@/components/auth/AuthLogout"
import ControllerBindingsModal from "@/components/modals/ControllerBindingsModal"
import ProjectFormModal from "@/components/modals/ProjectFormModal"
import SplashLogo from "@/components/SplashLogo"
import AuthCallback from "@/components/auth/AuthCallback"
import ConfigListPage from "@/pages/ConfigList"
import Dashboard from "@/pages/Dashboard"
import Plain from "@/pages/Plain"
import { Route, Routes, useLocation } from "react-router"
import StartupProgress from "@/components/StartupProgress"
import AboutModal from "./components/modals/Aboutmodal"
import SettingsModal from "./components/modals/SettingsModal"
import ControllerDetails from "@/components/controllers/ControllerDetails"
import ControllerManagementDialog from "@/components/controllers/ControllerManagementDialog"
import DeviceConfigurationEditor from "@/components/controllers/DeviceConfigurationEditor"
import InstallFirmwareDrawer from "@/components/controllers/InstallFirmwareDrawer"
import ErrorFallback from "@/components/ErrorFallback"
import { useState } from "react"
import { ErrorBoundary } from "react-error-boundary"

export function AppRoutes() {
  const location = useLocation()
  const state = location.state as { backgroundLocation?: Location }

  // The controller management leads back to the page it was opened from
  const { pathname } = state?.backgroundLocation || location
  const [lastPage, setLastPage] = useState("/home")
  if (!pathname.startsWith("/controllers") && pathname !== lastPage)
    setLastPage(pathname)

  return (
    <>
      <Routes location={state?.backgroundLocation || location}>
        <Route path="/" element={<Plain />}>
          <Route index element={<SplashLogo />} />
        </Route>
        <Route path="/start" element={<Plain />}>
          <Route index element={<StartupProgress />} />
        </Route>
        <Route path="/home" element={<App />}>
          <Route index element={<Dashboard />} />
        </Route>
        <Route path="/home/:content" element={<App />}>
          <Route index element={<Dashboard />} />
        </Route>
        <Route path="/config/:configId?" element={<App />}>
          <Route index element={<ConfigListPage />} />
        </Route>
        <Route path="/controllers" element={<App />}>
          <Route
            element={
              <ErrorBoundary FallbackComponent={ErrorFallback}>
                <ControllerManagementDialog previousPage={lastPage} />
              </ErrorBoundary>
            }
          >
            <Route index element={null} />
            <Route path=":serial" element={<ControllerDetails />}>
              <Route path="install" element={<InstallFirmwareDrawer />} />
            </Route>
          </Route>
          <Route
            path=":serial/config/:device?"
            element={
              <ErrorBoundary FallbackComponent={ErrorFallback}>
                <DeviceConfigurationEditor />
              </ErrorBoundary>
            }
          />
        </Route>
        <Route index path="/index.html" element={<App />} />

        <Route path="/auth" element={<Plain />}>
          <Route path="login" element={<AuthLogin />} />
          <Route path="logout" element={<AuthLogout />} />
          <Route
            path="callback/login"
            element={<AuthCallback variant="login" />}
          />
          <Route
            path="callback/logout"
            element={<AuthCallback variant="logout" />}
          />
        </Route>
      </Routes>

      {/* Modal overlay - only when opened with background state */}
      {state?.backgroundLocation && (
        <Routes>
          <Route path="/project/new" element={<ProjectFormModal />} />
          <Route path="/project/edit" element={<ProjectFormModal />} />
          <Route path="/bindings" element={<ControllerBindingsModal />} />
          <Route path="/about" element={<AboutModal />} />
          <Route path="/settings" element={<SettingsModal />} />
        </Routes>
      )}

      {/* Support direct link to modal route (no background) */}
      {!state?.backgroundLocation && location.pathname === "/project/new" && (
        <ProjectFormModal />
      )}
      {!state?.backgroundLocation && location.pathname === "/bindings" && (
        <ControllerBindingsModal />
      )}
    </>
  )
}
