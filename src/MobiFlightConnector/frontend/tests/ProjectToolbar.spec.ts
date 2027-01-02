import { Locator, Page } from "@playwright/test"
import { test, expect } from "./fixtures"
import { ConfigFile, Project } from "../src/types"
import { MobiFlightPage } from "./fixtures/MobiFlightPage"

test("Confirm project name can be renamed", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const projectNameLabel = page.getByTestId("project-name-label")
  await expect(projectNameLabel.getByText("Test Project")).toBeVisible()

  const projectContextMenu = projectNameLabel.getByRole("button", {
    name: "Open menu",
  })
  await projectContextMenu.click()
  await page.getByRole("menuitem", { name: "Rename" }).click()
  await expect(projectNameLabel.getByRole("textbox")).toBeVisible()

  const textbox = projectNameLabel.getByRole("textbox")

  await configListPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
  await textbox.fill("Test Project Renamed")
  await textbox.press("Enter")
  await expect(projectNameLabel.getByText("Test Project Renamed")).toBeVisible()
  const postedCommands =
    await configListPage.mobiFlightPage.getTrackedCommands()
  const lastCommand = postedCommands!.pop()
  expect(lastCommand.key).toEqual("CommandProjectToolbar")
  expect(lastCommand.payload.action).toEqual("rename")
  expect(lastCommand.payload.value).toEqual("Test Project Renamed")

  await projectContextMenu.click()
  await page.getByRole("menuitem", { name: "Rename" }).click()
  await expect(projectNameLabel.getByRole("textbox")).toBeVisible()
  await textbox.fill("Test Project Renamed Again")
  await textbox.press("Escape")
  await expect(projectNameLabel.getByText("Test Project Renamed")).toBeVisible()
})

test.describe("Project reload from disk", () => {
  let projectContextMenu: Locator

  test.beforeEach(async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    projectContextMenu = page
      .getByTestId("project-name-label")
      .getByRole("button", { name: "Open menu" })
    await configListPage.mobiFlightPage.trackCommand("CommandMainMenu")
  })

  test("Reload without unsaved changes sends reload command immediately", async ({
    configListPage,
    page,
  }) => {
    await projectContextMenu.click()
    await page.getByRole("menuitem", { name: "Reload from disk" }).click()

    await expect(page.getByRole("dialog")).toHaveCount(0)
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandMainMenu")
    expect(lastCommand.payload.action).toEqual("file.reload")
  })

  test("Reload with unsaved changes asks for confirmation and reloads on discard", async ({
    configListPage,
    page,
  }) => {
    await configListPage.mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await projectContextMenu.click()
    await page.getByRole("menuitem", { name: "Reload from disk" }).click()

    const dialog = page.getByRole("dialog")
    await expect(dialog.getByText("Discard changes?")).toBeVisible()
    let postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(
      postedCommands!.filter((c) => c.payload.action === "file.reload"),
    ).toHaveLength(0)

    await dialog.getByRole("button", { name: "Discard changes" }).click()
    await expect(dialog).toHaveCount(0)

    postedCommands = await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandMainMenu")
    expect(lastCommand.payload.action).toEqual("file.reload")
  })

  test("Reload with unsaved changes does nothing when user keeps editing", async ({
    configListPage,
    page,
  }) => {
    await configListPage.mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await projectContextMenu.click()
    await page.getByRole("menuitem", { name: "Reload from disk" }).click()

    const dialog = page.getByRole("dialog")
    await dialog.getByRole("button", { name: "Keep editing" }).click()
    await expect(dialog).toHaveCount(0)

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(
      postedCommands!.filter((c) => c.payload.action === "file.reload"),
    ).toHaveLength(0)
  })
})

test.describe("Test execution toolbar", () => {
  let toolbar: Locator

  test.beforeEach(async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    toolbar = page.getByRole("toolbar").first()
    await expect(toolbar).toBeVisible()
  })

  test("Confirm AutoRun works correctly", async ({ configListPage }) => {
    await configListPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
    const autoRunButton = toolbar.getByRole("button", { name: "Auto" })
    await expect(autoRunButton).toBeVisible()
    await autoRunButton.click()
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("toggleAutoRun")
  })

  test("Confirm Run works correctly", async ({ configListPage }) => {
    await configListPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
    const runButton = toolbar.getByRole("button", { name: "Run", exact: true })
    await expect(runButton).toBeVisible()
    await runButton.click()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("run")

    // Simulate that the config is running
    await configListPage.updateExecutionState({
      IsRunning: true,
      IsTesting: false,
      RunAvailable: false,
      TestAvailable: false,
    })
    await expect(runButton).not.toBeVisible()

    const stopButton = toolbar.getByRole("button", { name: "Stop" })
    await expect(stopButton).toBeVisible()

    const testButton = toolbar.getByRole("button", { name: "Test" })
    await expect(testButton).toBeDisabled()
  })

  test("Confirm Test works correctly", async ({ configListPage }) => {
    await configListPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
    const testButton = toolbar.getByRole("button", {
      name: "Test",
      exact: true,
    })
    await expect(testButton).toBeVisible()
    await testButton.click()
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("test")

    // Simulate that the config is running
    await configListPage.updateExecutionState({
      IsRunning: false,
      IsTesting: true,
      RunAvailable: false,
      TestAvailable: false,
    })

    await expect(testButton).not.toBeVisible()
    const stopButton = toolbar.getByRole("button", { name: "Stop" })
    await expect(stopButton).toBeVisible()

    const runButton = toolbar.getByRole("button", { name: "Run" })
    await expect(runButton).toBeDisabled()
  })

  test("Confirm Stop works correctly", async ({ configListPage }) => {
    await configListPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
    const stopButton = toolbar.getByRole("button", { name: "Stop" })
    await expect(stopButton).not.toBeVisible()

    // Simulate that the config is running
    await configListPage.updateExecutionState({
      IsRunning: true,
      IsTesting: false,
      RunAvailable: false,
      TestAvailable: false,
    })

    await expect(stopButton).toBeVisible()
    await stopButton.click()
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("stop")
  })
})

test.describe("Test profile tabs basic features", () => {
  test("Confirm file tabs count is correct", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const tabs = page.getByRole("tablist").getByRole("tab", { name: "Config" })
    await expect(tabs).toHaveCount(3)
  })

  test("Confirm file tab actions work", async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandActiveConfigFile")

    // Select the second tab
    const secondTab = page.getByRole("tablist").getByRole("tab").nth(1)
    await secondTab.click()
    let postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    let lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandActiveConfigFile")
    expect(lastCommand.payload.index).toEqual(1)

    // Rename the second tab
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")
    const secondTabContextMenu = page
      .getByRole("tablist")
      .getByRole("tab")
      .nth(1)
      .getByRole("button", { name: "Open menu" })
    await secondTabContextMenu.click()
    // the overlay is not nested in the dom
    // we have to use the page locator to find it
    await page.getByRole("menuitem", { name: "Rename" }).click()
    const secondTabTextbox = secondTab.getByRole("textbox")
    await secondTabTextbox.fill("Config 2 Renamed")
    await secondTabTextbox.press("Enter")

    postedCommands = await configListPage.mobiFlightPage.getTrackedCommands()
    lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandFileContextMenu")
    expect(lastCommand.payload.action).toEqual("rename")
    expect(lastCommand.payload.index).toEqual(1)
    expect(lastCommand.payload.file.Label).toEqual("Config 2 Renamed")

    // Remove the second tab
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await secondTabContextMenu.click()
    await page.getByRole("menuitem", { name: "Remove" }).click()
    postedCommands = await configListPage.mobiFlightPage.getTrackedCommands()
    lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandFileContextMenu")
    expect(lastCommand.payload.action).toEqual("remove")
    expect(lastCommand.payload.index).toEqual(1)
    expect(lastCommand.payload.file as ConfigFile).not.toBeNull()
  })

  test("Confirm a profile tab can be exported", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const tabs = page.getByRole("tablist").getByRole("tab")
    const firstTab = tabs.nth(0)
    const secondTab = tabs.nth(1)
    await expect(firstTab).toHaveAttribute("aria-selected", "true")
    await expect(secondTab).toHaveAttribute("aria-selected", "false")

    // Export the active tab
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")
    await firstTab.getByRole("button", { name: "Open menu" }).click()
    await page.getByRole("menuitem", { name: "Export..." }).click()

    let postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    let lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandFileContextMenu")
    expect(lastCommand.payload.action).toEqual("export")
    expect(lastCommand.payload.index).toEqual(0)
    expect(lastCommand.payload.file as ConfigFile).not.toBeNull()

    // Export a tab that is not active
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")
    await secondTab.getByRole("button", { name: "Open menu" }).click()
    await page.getByRole("menuitem", { name: "Export..." }).click()

    postedCommands = await configListPage.mobiFlightPage.getTrackedCommands()
    lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandFileContextMenu")
    expect(lastCommand.payload.action).toEqual("export")
    expect(lastCommand.payload.index).toEqual(1)
    expect((lastCommand.payload.file as ConfigFile).Label).toEqual(
      "Config 2 - Normal label",
    )
    await expect(secondTab).toHaveAttribute("aria-selected", "false")
  })

  test("Confirm rename works on a tab that is not active", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const thirdTab = page.getByRole("tablist").getByRole("tab").nth(2)
    await expect(thirdTab).toHaveAttribute("aria-selected", "false")

    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")
    await thirdTab.getByRole("button", { name: "Open menu" }).click()
    await page.getByRole("menuitem", { name: "Rename" }).click()

    const textbox = thirdTab.getByRole("textbox")
    await textbox.fill("Config 3 Renamed")
    await textbox.press("Enter")

    await expect(thirdTab).toHaveAttribute("title", "Config 3 Renamed")
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandFileContextMenu")
    expect(lastCommand.payload.action).toEqual("rename")
    expect(lastCommand.payload.index).toEqual(2)
    expect(lastCommand.payload.file.Label).toEqual("Config 3 Renamed")
  })

  test("Confirm profile tabs can be moved left and right", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const tabs = page.getByRole("tablist").getByRole("tab")
    const openTabMenu = (index: number) =>
      tabs.nth(index).getByRole("button", { name: "Open menu" }).click()
    const moveLeft = page.getByRole("menuitem", { name: "Move left" })
    const moveRight = page.getByRole("menuitem", { name: "Move right" })

    await test.step("First tab cannot move left, last tab cannot move right", async () => {
      await openTabMenu(0)
      await expect(moveLeft).toBeDisabled()
      await expect(moveRight).toBeEnabled()
      await page.keyboard.press("Escape")

      await openTabMenu(2)
      await expect(moveLeft).toBeEnabled()
      await expect(moveRight).toBeDisabled()
      await page.keyboard.press("Escape")
    })

    await test.step("Moving the active tab right sends the command and keeps it active", async () => {
      await expect(tabs.nth(0)).toHaveAttribute("aria-selected", "true")
      await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

      await openTabMenu(0)
      await moveRight.click()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!
        .filter((c) => c.key === "CommandFileContextMenu")
        .pop()
      expect(lastCommand.payload.action).toEqual("moveRight")
      expect(lastCommand.payload.index).toEqual(0)
      await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")
    })
  })
})

test.describe("Test profile selection when merging an existing project", () => {
  const mergedProfiles = [
    { FileName: "Merged1", Label: "Merged 1", ConfigItems: [] },
    { FileName: "Merged2", Label: "Merged 2", ConfigItems: [] },
  ]

  const getTabs = (page: Page) => page.getByRole("tablist").getByRole("tab")

  const publishProfiles = async (
    backend: MobiFlightPage,
    firstLabel: string,
    additionalProfiles: typeof mergedProfiles = [],
  ) => {
    const project = (await backend.getTestProjectData()) as Project
    const [firstProfile, ...otherProfiles] = project.ConfigFiles
    await backend.publishMessage({
      key: "Project",
      payload: {
        ...project,
        ConfigFiles: [
          { ...firstProfile, Label: firstLabel },
          ...otherProfiles,
          ...additionalProfiles,
        ],
      } as Project,
    })
    // The new label shows that the message has been processed
    await expect(
      getTabs(backend.page).nth(0).getByText(firstLabel, { exact: true }),
    ).toBeVisible()
  }

  const selectSecondProfileAndRequestMerge = async (
    backend: MobiFlightPage,
  ) => {
    const tabs = getTabs(backend.page)
    await expect(tabs).toHaveCount(3)
    await tabs.nth(1).getByRole("button").first().click()
    await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")

    await backend.trackCommand("CommandAddConfigFile")
    await backend.page
      .getByTestId("add-profile-tab-menu-regular")
      .getByRole("button", { name: "Open menu" })
      .click()
    await backend.page
      .getByRole("menuitem", { name: "From existing project" })
      .click()

    const commands = await backend.getTrackedCommands()
    expect(commands?.pop()).toMatchObject({
      key: "CommandAddConfigFile",
      payload: { type: "merge" },
    })
    // The file dialog can stay open for any time
    await backend.page.clock.runFor(1000)
  }

  test.beforeEach(async ({ configListPage, page }) => {
    await page.clock.install()
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
  })

  test("Confirm active profile is kept while the merge is pending or canceled", async ({
    configListPage,
    page,
  }) => {
    const backend = configListPage.mobiFlightPage
    await selectSecondProfileAndRequestMerge(backend)

    await publishProfiles(backend, "Not merged")
    await expect(getTabs(page).nth(1)).toHaveAttribute("aria-selected", "true")
  })

  test("Confirm first merged profile is selected after the merge", async ({
    configListPage,
    page,
  }) => {
    const backend = configListPage.mobiFlightPage
    const tabs = getTabs(page)
    await selectSecondProfileAndRequestMerge(backend)

    await publishProfiles(backend, "Merging", mergedProfiles)
    await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")

    await backend.publishMessage({
      key: "ProfilesMerged",
      payload: { FirstIndex: 3 },
    })
    await expect(tabs.nth(3)).toHaveAttribute("aria-selected", "true")

    // The backend publishes the project once more after the merge
    await publishProfiles(backend, "Merged", mergedProfiles)
    await expect(tabs.nth(3)).toHaveAttribute("aria-selected", "true")
  })

  test("Confirm active profile is kept when the merge is rolled back", async ({
    configListPage,
    page,
  }) => {
    const backend = configListPage.mobiFlightPage
    const tabs = getTabs(page)
    await selectSecondProfileAndRequestMerge(backend)

    await publishProfiles(backend, "Merging", mergedProfiles)
    await expect(tabs).toHaveCount(5)

    await publishProfiles(backend, "Rolled back")
    await expect(tabs).toHaveCount(3)
    await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")
  })
})

test.describe("Test profile tabs overflow features", () => {
  test.use({ viewport: { width: 800, height: 600 } })

  test("Confirm tab overflow indicators hide correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProfileCount(
      1,
    )
    const addTabMenu = page.getByTestId("add-profile-tab-menu-regular")
    const addTabMenuOverflow = page.getByTestId("add-profile-tab-menu-overflow")

    const tabOverflowIndicatorLeft = page.getByTestId(
      "tab-overflow-indicator-left",
    )
    const tabOverflowIndicatorRight = page.getByTestId(
      "tab-overflow-indicator-right",
    )
    const scrollLeftButton = page.getByTestId("tab-scroll-left")
    const scrollRightButton = page.getByTestId("tab-scroll-right")

    // Initially, no overflow indicators should be visible
    await expect(tabOverflowIndicatorLeft).toBeHidden()
    await expect(tabOverflowIndicatorRight).toBeHidden()

    // No scroll buttons should be visible
    await expect(scrollLeftButton).toBeHidden()
    await expect(scrollRightButton).toBeHidden()

    // Tab menu should show regular menu
    await expect(addTabMenuOverflow).toBeHidden()
    await expect(addTabMenu).toBeVisible()
  })

  test("Confirm tab overflow indicators show correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const addTabMenu = page.getByTestId("add-profile-tab-menu-regular")
    const addTabMenuOverflow = page.getByTestId("add-profile-tab-menu-overflow")

    const tabOverflowIndicatorLeft = page.getByTestId(
      "tab-overflow-indicator-left",
    )
    const tabOverflowIndicatorRight = page.getByTestId(
      "tab-overflow-indicator-right",
    )
    const scrollLeftButton = page.getByTestId("tab-scroll-left")
    const scrollRightButton = page.getByTestId("tab-scroll-right")

    // Add multiple tabs to cause overflow
    await expect(tabOverflowIndicatorLeft).toBeHidden()
    await expect(tabOverflowIndicatorRight).toBeVisible()

    // Scroll buttons should be visible
    await expect(scrollLeftButton).toBeVisible()
    await expect(scrollRightButton).toBeVisible()

    // Tab menu should show overflow menu
    await expect(addTabMenuOverflow).toBeVisible()
    await expect(addTabMenu).toBeHidden()

    // Scroll to the right to see the left overflow indicator
    // use mouse wheel
    const tabList = page.getByRole("tablist")
    await tabList.hover()
    await page.mouse.wheel(10, 0)

    await expect(tabOverflowIndicatorLeft).toBeVisible()
    await expect(tabOverflowIndicatorRight).toBeVisible()

    await expect(addTabMenu).toBeHidden()
    await expect(addTabMenuOverflow).toBeVisible()

    await page.mouse.wheel(1000, 0)
    await expect(tabOverflowIndicatorLeft).toBeVisible()
    await expect(tabOverflowIndicatorRight).toBeHidden()

    // tab menu updated
    // because we scrolled to the end of the tab list
    await expect(addTabMenu).toBeVisible()
    await expect(addTabMenuOverflow).toBeHidden()
  })

  test("Confirm scroll buttons work correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    // Add multiple tabs to cause overflow

    await configListPage.mobiFlightPage.initWithTestData()

    const scrollLeftButton = page.getByTestId("tab-scroll-left")
    const scrollRightButton = page.getByTestId("tab-scroll-right")

    const firstTab = page.getByRole("tablist").getByRole("tab").nth(0)
    const thirdTab = page.getByRole("tablist").getByRole("tab").nth(2)

    await expect(firstTab).toBeInViewport()
    await expect(thirdTab).not.toBeInViewport()

    // Scroll to the right end
    await scrollRightButton.click()
    await page.waitForTimeout(300)
    await scrollRightButton.click()
    await page.waitForTimeout(300)

    await expect(firstTab).not.toBeInViewport()
    await expect(thirdTab).toBeInViewport()

    // Scroll back to the left
    await scrollLeftButton.click()
    await page.waitForTimeout(300)
    await scrollLeftButton.click()
    await page.waitForTimeout(300)

    await expect(firstTab).toBeInViewport()
    await expect(thirdTab).not.toBeInViewport()
  })
})

test.describe("Profile tabs drag and drop", () => {
  test.beforeEach(async ({ configListPage }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
  })

  const startTabDrag = async (page: Page, tab: Locator) => {
    const box = (await tab.getByRole("button").first().boundingBox())!
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2)
    await page.mouse.down()
    await page.mouse.move(box.x + box.width / 2 + 10, box.y + box.height / 2, {
      steps: 3,
    })
    // Wait until the drag is active
    await expect(
      page.getByRole("tablist").locator('[role="tab"][data-dnd-dragging]'),
    ).toBeVisible()
  }

  const moveOverTab = async (page: Page, tab: Locator) => {
    const box = (await tab.boundingBox())!
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2, {
      steps: 10,
    })
  }

  test("Dragging the first tab onto the last tab moves it to the end", async ({
    configListPage,
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    await expect(tabs.nth(0)).toHaveAttribute("aria-selected", "true")
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await test.step("The tabs in between move aside while dragging", async () => {
      await startTabDrag(page, tabs.nth(0))
      await moveOverTab(page, tabs.nth(2))
      await expect(tabs.nth(1)).toHaveAttribute("style", /translate3d\(-/)
      await expect(tabs.nth(2)).toHaveAttribute("style", /translate3d\(-/)
    })

    await test.step("Dropping sends the move to the backend", async () => {
      await page.mouse.up()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!
        .filter((c) => c.key === "CommandFileContextMenu")
        .pop()
      expect(lastCommand.payload.action).toEqual("move")
      expect(lastCommand.payload.index).toEqual(0)
      expect(lastCommand.payload.targetIndex).toEqual(2)
      expect(lastCommand.payload.file.Label).toEqual("Config 1 - Normal label")
    })

    await test.step("The new order shows right away and the moved tab stays active", async () => {
      await expect(tabs.nth(0)).toHaveAttribute(
        "title",
        "Config 2 - Normal label",
      )
      await expect(tabs.nth(1)).toHaveAttribute(
        "title",
        "Config 3 - Normal label",
      )
      await expect(tabs.nth(2)).toHaveAttribute(
        "title",
        "Config 1 - Normal label",
      )
      await expect(tabs.nth(2)).toHaveAttribute("aria-selected", "true")
      await expect(tabs.nth(1)).not.toHaveAttribute("style", /translate3d/)
    })
  })

  test("Dragging the last tab onto the first tab moves it to the start", async ({
    configListPage,
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await startTabDrag(page, tabs.nth(2))
    await moveOverTab(page, tabs.nth(0))
    await expect(tabs.nth(0)).toHaveAttribute("style", /translate3d\([1-9]/)
    await page.mouse.up()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!
      .filter((c) => c.key === "CommandFileContextMenu")
      .pop()
    expect(lastCommand.payload.action).toEqual("move")
    expect(lastCommand.payload.index).toEqual(2)
    expect(lastCommand.payload.targetIndex).toEqual(0)

    await expect(tabs.nth(0)).toHaveAttribute(
      "title",
      "Config 3 - Normal label",
    )
    // The active tab was pushed one slot to the right
    await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")
  })

  test("Dropping a tab outside the tab bar keeps the order", async ({
    configListPage,
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await startTabDrag(page, tabs.nth(0))
    await moveOverTab(page, tabs.nth(2))
    await expect(tabs.nth(1)).toHaveAttribute("style", /translate3d\(-/)
    const row = (await page.getByRole("row").nth(3).boundingBox())!
    await page.mouse.move(row.x + 200, row.y + row.height / 2, { steps: 10 })
    await expect(tabs.nth(1)).not.toHaveAttribute("style", /translate3d/)
    await page.mouse.up()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(
      postedCommands!.filter((c) => c.key === "CommandFileContextMenu"),
    ).toHaveLength(0)
    await expect(tabs.nth(0)).toHaveAttribute(
      "title",
      "Config 1 - Normal label",
    )
    await expect(tabs.nth(0)).toHaveAttribute("aria-selected", "true")
  })

  test("Pressing Escape while dragging a tab keeps the order", async ({
    configListPage,
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await startTabDrag(page, tabs.nth(0))
    await moveOverTab(page, tabs.nth(2))
    await expect(tabs.nth(1)).toHaveAttribute("style", /translate3d\(-/)
    await page.keyboard.press("Escape")
    await page.mouse.up()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(
      postedCommands!.filter((c) => c.key === "CommandFileContextMenu"),
    ).toHaveLength(0)
    await expect(tabs.nth(0)).toHaveAttribute(
      "title",
      "Config 1 - Normal label",
    )
    await expect(tabs.nth(1)).not.toHaveAttribute("style", /translate3d/)
  })

  test("Clicking a tab still selects it and does not move it", async ({
    configListPage,
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    await configListPage.mobiFlightPage.trackCommand("CommandFileContextMenu")

    await tabs.nth(1).getByRole("button").first().click()
    await expect(tabs.nth(1)).toHaveAttribute("aria-selected", "true")
    await expect(tabs.nth(1)).toHaveAttribute(
      "title",
      "Config 2 - Normal label",
    )

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(
      postedCommands!.filter((c) => c.key === "CommandFileContextMenu"),
    ).toHaveLength(0)
  })

  test("Dropping a tab past the last tab moves it to the end", async ({
    page,
  }) => {
    const tabArea = page.getByRole("tablist")
    const tabs = tabArea.getByRole("tab")
    const area = (await tabArea.boundingBox())!

    await startTabDrag(page, tabs.nth(0))
    await page.mouse.move(area.x + area.width - 5, area.y + area.height / 2, {
      steps: 10,
    })
    await page.mouse.up()

    await expect(tabs.nth(0)).toHaveAttribute(
      "title",
      "Config 2 - Normal label",
    )
    await expect(tabs.nth(2)).toHaveAttribute(
      "title",
      "Config 1 - Normal label",
    )
  })

  test("Dropping a tab before the first tab moves it to the start", async ({
    page,
  }) => {
    const tabs = page.getByRole("tablist").getByRole("tab")
    const firstTab = (await tabs.nth(0).boundingBox())!

    await startTabDrag(page, tabs.nth(2))
    await page.mouse.move(0, firstTab.y + firstTab.height / 2, { steps: 10 })
    await page.mouse.up()

    await expect(tabs.nth(0)).toHaveAttribute(
      "title",
      "Config 3 - Normal label",
    )
    await expect(tabs.nth(1)).toHaveAttribute(
      "title",
      "Config 1 - Normal label",
    )
  })

  test("A dragged tab stays inside the tab area and is not see-through", async ({
    page,
  }) => {
    const tabArea = page.getByRole("tablist")
    const draggedTab = tabArea.locator('[role="tab"][data-dnd-dragging]')
    const tabs = tabArea.getByRole("tab")
    const area = (await tabArea.boundingBox())!
    const viewport = page.viewportSize()!

    await startTabDrag(page, tabs.nth(1))

    await test.step("The dragged tab has a solid background", async () => {
      await expect(draggedTab).toHaveCSS("opacity", "1")
    })

    await test.step("Moving far to the left stops at the left edge", async () => {
      await page.mouse.move(0, area.y + area.height / 2, { steps: 10 })
      await expect
        .poll(async () => (await draggedTab.boundingBox())!.x)
        .toBeGreaterThanOrEqual(area.x - 1)
    })

    await test.step("Moving far to the right stops at the right edge", async () => {
      await page.mouse.move(viewport.width - 1, area.y + area.height / 2, {
        steps: 10,
      })
      await expect
        .poll(async () => {
          const box = (await draggedTab.boundingBox())!
          return box.x + box.width
        })
        .toBeLessThanOrEqual(area.x + area.width + 1)
    })

    await page.keyboard.press("Escape")
    await page.mouse.up()
  })
})
