import { HubHopState } from "../src/types/messages"
import { test, expect } from "./fixtures"

test("Confirm HubHop update notifications show correctly", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const hubhopToast = page.getByTestId("toast-hubhop-auto-update")
  await expect(hubhopToast).not.toBeVisible()

  await configListPage.mobiFlightPage.publishCommand({
    key: "HubHopState",
    payload: {
      ShouldUpdate: true,
      Result: "Pending",
      UpdateProgress: 0,
    } as HubHopState,
  })

  await expect(hubhopToast).toBeVisible()

  const updateButton = hubhopToast.getByRole("button")
  await configListPage.mobiFlightPage.trackCommand("CommandMainMenu")
  await updateButton.click()

  const commandsAfterClick =
    await configListPage.mobiFlightPage.getTrackedCommands()
  expect(commandsAfterClick).toHaveLength(1)
  expect(commandsAfterClick![0].key).toBe("CommandMainMenu")
  expect(commandsAfterClick![0].payload.action).toBe("extras.hubhop.download")

  // Simulate update in progress
  await configListPage.mobiFlightPage.publishCommand({
    key: "HubHopState",
    payload: {
      ShouldUpdate: true,
      Result: "InProgress",
      UpdateProgress: 0,
    },
  })

  const progressBar = hubhopToast.getByRole("progressbar")
  await expect(hubhopToast).toHaveCount(1)
  await expect(hubhopToast).toBeVisible()
  await expect(progressBar).toBeVisible()

  await configListPage.mobiFlightPage.publishCommand({
    key: "HubHopState",
    payload: {
      ShouldUpdate: true,
      Result: "Success",
      UpdateProgress: 100,
    },
  })

  await expect(hubhopToast).not.toBeVisible({ timeout: 5000 })
})

test("HubHop update notification can be dismissed by clicking it", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const hubhopToast = page.getByTestId("toast-hubhop-auto-update")
  await expect(hubhopToast).not.toBeVisible()

  await configListPage.mobiFlightPage.publishCommand({
    key: "HubHopState",
    payload: {
      ShouldUpdate: true,
      Result: "Pending",
      UpdateProgress: 0,
    } as HubHopState,
  })

  await expect(hubhopToast).toBeVisible()

  await hubhopToast.click()

  await expect(hubhopToast).not.toBeVisible()
})

test.describe("Generic Notifications tests", () => {
  test("Confirm Auto-Bind Controller Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastAutoBindControllerSuccessful = page.getByTestId(
      "toast-autobind-controllers-successful",
    )
    await expect(toastAutoBindControllerSuccessful).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "ControllerAutoBindSuccessful",
        Context: { Count: "1", Controllers: "Alpha Flight Controls" },
      },
    })

    await expect(toastAutoBindControllerSuccessful).toBeVisible()
  })

  test("Confirm Manual Binding Required Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastManualBindingRequired = page.getByTestId(
      "toast-manual-binding-required",
    )
    await expect(toastManualBindingRequired).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "ControllerManualBindRequired",
        Context: { Count: "2", Controllers: "Alpha Flight Controls" },
      },
    })

    await expect(toastManualBindingRequired).toBeVisible()
  })

  test("Confirm Project File Extension Migrated Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastFileExtensionMigration = page.getByTestId(
      "toast-file-extension-migrated",
    )
    await expect(toastFileExtensionMigration).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "ProjectFileExtensionMigrated",
        Context: {},
      },
    })

    await expect(toastFileExtensionMigration).toBeVisible()
  })

  test("Firmware update notification leads to the controller management", async ({
    configListPage,
    page,
  }) => {
    await page.clock.install()
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastFirmwareUpdate = page.getByTestId(
      "toast-firmware-update-available",
    )
    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "3" } },
    })
    await expect(toastFirmwareUpdate).toContainText(
      "3 of your controllers can be updated.",
    )

    // a board plugged in later replaces the notification with the new count
    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "1" } },
    })
    await expect(toastFirmwareUpdate).toHaveCount(1)
    await expect(toastFirmwareUpdate).toContainText(
      "One of your controllers can be updated.",
    )

    await toastFirmwareUpdate
      .getByRole("button", { name: "Show controllers" })
      .click()
    await expect(page).toHaveURL(/\/controllers$/)
    await expect(toastFirmwareUpdate).not.toBeVisible()

    // a click on the toast itself only hides it
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "2" } },
    })
    await toastFirmwareUpdate.getByText("2 of your controllers").click()
    await expect(toastFirmwareUpdate).not.toBeVisible()
    await expect(page).toHaveURL(/\/config$/)

    // it closes on its own after a while, like the other notifications
    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "2" } },
    })
    await expect(toastFirmwareUpdate).toBeVisible()
    await page.clock.fastForward(10_000)
    await expect(toastFirmwareUpdate).not.toBeVisible()
  })

  test("New controller notification leads to its details", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    for (const port of ["COM5", "COM6"]) {
      await configListPage.mobiFlightPage.publishMessage({
        key: "Notification",
        payload: {
          Event: "NewControllerFound",
          Context: {
            Name: "Arduino Mega 2560",
            Port: port,
            Serial: `PORT-${port}`,
          },
        },
      })
    }
    // one notification per board; a click on the toast itself only hides it
    const toastOtherController = page.getByTestId(
      "toast-new-controller-PORT-COM5",
    )
    await toastOtherController.getByText("COM5").click()
    await expect(toastOtherController).not.toBeVisible()
    await expect(page).not.toHaveURL(/\/controllers/)
    const toastNewController = page.getByTestId(
      "toast-new-controller-PORT-COM6",
    )
    await expect(toastNewController).toContainText(
      "Arduino Mega 2560 at COM6 can be set up for MobiFlight.",
    )

    await toastNewController
      .getByRole("button", { name: "Show controller" })
      .click()
    await expect(page).toHaveURL(/\/controllers\/PORT-COM6$/)
    await expect(toastNewController).not.toBeVisible()
  })

  test("Controller notifications stay away in the controller management", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const { mobiFlightPage } = configListPage
    const toastFirmwareUpdate = page.getByTestId(
      "toast-firmware-update-available",
    )

    await mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "1" } },
    })
    await toastFirmwareUpdate
      .getByRole("button", { name: "Show controllers" })
      .click()
    await expect(page).toHaveURL(/\/controllers$/)
    await expect(
      page.getByRole("button", { name: "Open classic controller settings" }),
    ).toBeVisible()

    await mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "FirmwareUpdateAvailable", Context: { Count: "2" } },
    })
    await mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "NewControllerFound",
        Context: {
          Name: "Arduino Mega 2560",
          Port: "COM5",
          Serial: "PORT-COM5",
        },
      },
    })
    // other notifications still show, so the controller ones had their chance
    await mobiFlightPage.publishMessage({
      key: "Notification",
      payload: { Event: "SimConnectionLost", Context: { SimType: "MSFS" } },
    })
    await expect(page.getByTestId("toast-sim-connection-lost")).toBeVisible()
    await expect(toastFirmwareUpdate).toHaveCount(0)
    await expect(
      page.getByTestId("toast-new-controller-PORT-COM5"),
    ).toHaveCount(0)
  })

  test("Confirm Sim Connection Lost Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastSimConnectionLost = page.getByTestId("toast-sim-connection-lost")
    await expect(toastSimConnectionLost).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "SimConnectionLost",
        Context: { SimType: "SimConnect" },
      },
    })

    await expect(toastSimConnectionLost).toBeVisible()
    await expect(toastSimConnectionLost).toContainText("Connection Lost")
    await expect(toastSimConnectionLost).toContainText("SimConnect")
  })

  test("Confirm Sim Stopped Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastSimStopped = page.getByTestId("toast-sim-stopped")
    await expect(toastSimStopped).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "SimStopped",
        Context: {},
      },
    })

    await expect(toastSimStopped).toBeVisible()
    await expect(toastSimStopped).toContainText("Flight Simulator Closed")
  })

  test("Confirm Test Mode Exception Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastTestModeException = page.getByTestId("toast-test-mode-exception")
    await expect(toastTestModeException).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "TestModeException",
        Context: { ErrorMessage: "Test error occurred" },
      },
    })

    await expect(toastTestModeException).toBeVisible()
    await expect(toastTestModeException).toContainText("Test Mode Error")
    await expect(toastTestModeException).toContainText("Test error occurred")
  })

  test("Confirm Project File Load Error Notification shows correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const toastProjectFileLoadError = page.getByTestId(
      "toast-project-file-load-error",
    )
    await expect(toastProjectFileLoadError).not.toBeVisible()

    await configListPage.mobiFlightPage.publishMessage({
      key: "Notification",
      payload: {
        Event: "ProjectFileLoadError",
        Context: {
          FileName: "testFile.mf",
          ErrorMessage: "Test error occurred",
        },
      },
    })

    await expect(toastProjectFileLoadError).toBeVisible()
    await expect(toastProjectFileLoadError).toContainText(
      "Project could not be loaded",
    )
    await expect(toastProjectFileLoadError).toContainText("testFile.mf")
    await expect(toastProjectFileLoadError).toContainText("Test error occurred")
  })
})
