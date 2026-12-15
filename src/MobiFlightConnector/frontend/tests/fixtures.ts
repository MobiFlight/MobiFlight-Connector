/* eslint-disable react-hooks/rules-of-hooks */
import { test as base } from "@playwright/test"
import { MobiFlightPage } from "./fixtures/MobiFlightPage"
import { StartupPage } from "./fixtures/StartupPage"
import { ConfigListPage } from "./fixtures/ConfigListPage"
import { DashboardPage } from "./fixtures/DashboardPage"
import { ControllerManagementPage } from "./fixtures/ControllerManagementPage"

// Declare the types of your fixtures.
type MFFixtures = {
  mobiFlightPage: MobiFlightPage
  startupPage: StartupPage
  dashboardPage: DashboardPage
  configListPage: ConfigListPage
  controllerManagementPage: ControllerManagementPage
}

export const test = base.extend<MFFixtures>({
  startupPage: async ({ page }, use) => {
    const settingsPage = new StartupPage(new MobiFlightPage(page))
    await use(settingsPage)
  },
  configListPage: async ({ page }, use) => {
    const configListPage = new ConfigListPage(new MobiFlightPage(page))
    await use(configListPage)
  },
  dashboardPage: async ({ page }, use) => {
    const dashboardPage = new DashboardPage(new MobiFlightPage(page))
    await use(dashboardPage)
  },
  controllerManagementPage: async ({ page }, use) => {
    const controllerManagementPage = new ControllerManagementPage(
      new MobiFlightPage(page),
    )
    await use(controllerManagementPage)
  },
  mobiFlightPage: async ({ page }, use) => {
    const mobiFlightPage = new MobiFlightPage(page)
    await use(mobiFlightPage)
  }
})

export { expect } from "@playwright/test"
