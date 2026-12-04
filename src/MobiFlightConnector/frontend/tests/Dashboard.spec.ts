import { ExecutionState } from "../src/types/messages"
import { test, expect } from "./fixtures"
import msfsPresetsResponse from "./data/inputaction/msfspresets.testdata.json" with { type: "json" }
import xplanePresetsResponse from "./data/inputaction/xplanepresets.testdata.json" with { type: "json" }

test.describe("Project view tests", () => {
  test("Confirm empty project view content and actions", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()

    await expect(
      page.getByText("Create your first project to get started"),
    ).toBeVisible()

    const recentProjectFilter = page.getByTestId("recent-projects-filter-bar")
    await expect(recentProjectFilter).not.toBeVisible()

    const createProjectButton = page.getByRole("button", { name: "Project" })
    await expect(createProjectButton).toBeVisible()
    await expect(createProjectButton).toHaveCount(1)
  })

  test("Confirm project view with test data has correct content", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps({
      Name: "Test Project",
      Sim: "msfs",
      ControllerBindings: [
        {
          BoundController: { Name: "ProtoBoard-v2", Serial: "SN-3F1-FDD" },
          OriginalController: { Name: "ProtoBoard-v2", Serial: "SN-3F1-FDD" },
          Status: "Match",
        },
        {
          BoundController: null,
          OriginalController: { Name: "MobiFlight Board", Serial: "SN-12345" },
          Status: "Missing",
        },
        {
          BoundController: {
            Name: "Alpha Flight Controls",
            Serial: "JS-67890",
          },
          OriginalController: {
            Name: "Alpha Flight Controls",
            Serial: "JS-67891",
          },
          Status: "AutoBind",
        },
        {
          BoundController: {
            Name: "Bravo Throttle Quadrant",
            Serial: "JS-b0875190-3b89-11ed-8007-444553540000",
          },
          OriginalController: {
            Name: "Bravo Throttle Quadrant",
            Serial: "JS-b0875190-3b89-11ed-8007-444553540000",
          },
          Status: "Match",
        },
        {
          BoundController: {
            Name: "miniCOCKPIT miniFCU",
            Serial: "SN-E98-277",
          },
          OriginalController: {
            Name: "miniCOCKPIT miniFCU",
            Serial: "SN-E98-277",
          },
          Status: "Match",
        },
      ],
    })

    const currentProjectCard = page.getByTestId("project-card")
    await expect(currentProjectCard).toBeVisible()
    await expect(
      currentProjectCard.getByRole("heading", { name: "Test Project" }),
    ).toBeVisible()

    const controllerIcons = currentProjectCard
      .getByTestId("controller-icons")
      .getByTestId("controller-icon")
    await expect(controllerIcons).toHaveCount(5)
    await expect(controllerIcons.nth(0)).toHaveAttribute(
      "title",
      "miniCOCKPIT miniFCU - Controller connected",
    )
    await expect(controllerIcons.nth(1)).toHaveAttribute(
      "title",
      "Bravo Throttle Quadrant - Controller connected",
    )
    await expect(controllerIcons.nth(2)).toHaveAttribute(
      "title",
      "ProtoBoard-v2 - Controller connected",
    )
    await expect(controllerIcons.nth(3)).toHaveAttribute(
      "title",
      "Alpha Flight Controls - Auto-bound controller",
    )
    await expect(controllerIcons.nth(4)).toHaveAttribute(
      "title",
      "MobiFlight Board - Controller missing",
    )

    const bindingIssueIcon = currentProjectCard.getByTestId(
      "controller-binding-issue-icon",
    )

    await expect(bindingIssueIcon).toBeVisible()
    await expect(bindingIssueIcon).toHaveAttribute(
      "title",
      "Click to view controller binding issues",
    )

    const dialog = page.getByRole("dialog", { name: "Controller Bindings" })
    await expect(dialog).not.toBeVisible()
    await bindingIssueIcon.click()
    await expect(dialog).toBeVisible()
  })

  test("Confirm project shows more indicator correctly", async ({
    dashboardPage,
    page,
  }) => {
    const controllerBindings = [
      {
        BoundController: "ProtoBoard-v2/ SN-3F1-FDD",
        OriginalController: "ProtoBoard-v2/ SN-3F1-FDD",
        Status: "Match",
      },
      {
        BoundController: null,
        OriginalController: "MobiFlight Board / SN-12345",
        Status: "Missing",
      },
      {
        BoundController: "Alpha Flight Controls / JS-67890",
        OriginalController: "Alpha Flight Controls / JS-67891",
        Status: "AutoBind",
      },
      {
        BoundController:
          "Bravo Throttle Quadrant / JS-b0875190-3b89-11ed-8007-444553540000",
        OriginalController:
          "Bravo Throttle Quadrant / JS-b0875190-3b89-11ed-8007-444553540000",
        Status: "Match",
      },
      {
        BoundController: "miniCOCKPIT miniFCU/ SN-E98-277",
        OriginalController: "miniCOCKPIT miniFCU/ SN-E98-277",
        Status: "Match",
      },
      {
        BoundController: null,
        Status: "Missing",
        OriginalController:
          "Behringer X-Touch Mini / MI-b0875190-3b89-11ed-8007-444553540001",
      },
      {
        BoundController:
          "Alpha Flight Controls / JS-b0875190-3b89-11ed-8007-444553540000",
        Status: "RequiresManualBind",
        OriginalController:
          "Alpha Flight Controls / JS-b0875190-3b89-11ed-8007-444553540000",
      },
    ]

    const sixBindingsWithMatch = controllerBindings
      .slice(0, 6)
      .map((cb) => ({ ...cb, Status: "Match" }))
    const sevenBindingsWithMatch = controllerBindings
      .slice(0, 7)
      .map((cb) => ({ ...cb, Status: "Match" }))
    const sixBindingsWithError = controllerBindings
      .slice(0, 6)
      .map((cb) => ({ ...cb, Status: "RequiresManualBind" }))
    const currentProjectCard = page.getByTestId("project-card")

    const bindingIssueIcon = currentProjectCard.getByTestId(
      "controller-binding-issue-icon",
    )
    const moreControllersIndicator = currentProjectCard.getByTestId(
      "more-controllers-indicator",
    )

    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps({
      Name: "Test Project",
      Sim: "msfs",
      ControllerBindings: sixBindingsWithMatch,
    })

    await expect(bindingIssueIcon).not.toBeVisible()
    await expect(moreControllersIndicator).not.toBeVisible()

    await dashboardPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps({
      Name: "Test Project",
      Sim: "msfs",
      ControllerBindings: sevenBindingsWithMatch,
    })

    await expect(bindingIssueIcon).not.toBeVisible()
    await expect(moreControllersIndicator).toBeVisible()
    await expect(moreControllersIndicator.getByText("+1")).toBeVisible()

    await dashboardPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps({
      Name: "Test Project",
      Sim: "msfs",
      ControllerBindings: sixBindingsWithError,
    })

    await expect(bindingIssueIcon).toBeVisible()
    await expect(moreControllersIndicator).toBeVisible()
    await expect(moreControllersIndicator.getByText("+1")).toBeVisible()
  })

  test("Navigate to project view via click on title", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()
    const currentProjectCard = page.getByTestId("project-card")

    // Verify we navigate to config route
    await currentProjectCard.getByRole("button").nth(0).click()
    await expect(page).toHaveURL(/.*\/config((\/|\?).*)?/)
  })

  test("Navigate to project view via double click on card", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const currentProjectCard = page.getByTestId("project-card")
    await currentProjectCard.first().dblclick()

    await expect(page).toHaveURL(/.*\/config((\/|\?).*)?/)
  })

  test("Start and Stop config execution", async ({
    dashboardPage,
    configListPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()
    await dashboardPage.mobiFlightPage.trackCommand("CommandProjectToolbar")
    const currentProjectCard = page.getByTestId("project-card")

    // Verify correct start and stop messages
    await currentProjectCard
      .getByTestId("project-card-start-stop-button")
      .click()
    let postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()
    let lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("run")

    // Simulate that the config is running
    await configListPage.updateExecutionState({
      IsRunning: true,
      IsTesting: false,
      RunAvailable: false,
      TestAvailable: false,
    } as ExecutionState)

    await currentProjectCard
      .getByTestId("project-card-start-stop-button")
      .click()

    postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()
    lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandProjectToolbar")
    expect(lastCommand.payload.action).toEqual("stop")
  })
})

test.describe("Project settings modal features", () => {
  test("Create new project in modal", async ({ dashboardPage, page }) => {
    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const fsuipcCheckbox = createProjectDialog.getByLabel("FSUIPC")
    const prosimCheckbox = createProjectDialog.getByLabel("ProSim")
    const projectNameInput = createProjectDialog.getByLabel("Project Name")
    const createButton = createProjectDialog.getByRole("button", {
      name: "Create",
    })

    const projectOptions = [
      {
        name: "MSFS no FSUIPC",
        value: "msfs",
        simLabel: "Microsoft Flight Simulator",
        fsuipc: { click: false, use: false },
        prosim: { click: false, use: false },
        aircraft: [{ Vendor: "Microsoft", Name: "Generic" }],
      },
      {
        name: "MSFS with FSUIPC",
        value: "msfs",
        simLabel: "Microsoft Flight Simulator",
        fsuipc: { click: true, use: true },
        prosim: { click: false, use: false },
        aircraft: [{ Vendor: "Microsoft", Name: "Generic" }],
      },
      {
        name: "X-Plane",
        value: "xplane",
        simLabel: "X-Plane",
        fsuipc: { click: false, use: false },
        prosim: { click: false, use: false },
        aircraft: [{ Vendor: "Laminar Research", Name: "Generic" }],
      },
      {
        name: "Prepar3D",
        value: "p3d",
        simLabel: "Prepar3D",
        fsuipc: { click: false, use: true },
        prosim: { click: false, use: false },
        aircraft: [],
      },
      {
        name: "FSX / FS2004",
        value: "fsx",
        simLabel: "FSX / FS2004",
        fsuipc: { click: false, use: true },
        prosim: { click: false, use: false },
        aircraft: [],
      },
      {
        name: "MSFS with ProSim",
        value: "msfs",
        simLabel: "Microsoft Flight Simulator",
        fsuipc: { click: false, use: false },
        prosim: { click: true, use: true },
        aircraft: [{ Vendor: "Microsoft", Name: "Generic" }],
      },
    ]

    for (const option of projectOptions) {
      await dashboardPage.gotoPage()
      await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")

      await createProjectButton.click()

      await projectNameInput.fill(option.name)

      const simOption = createProjectDialog.getByRole("radio", {
        name: option.value,
      })

      await simOption.click()
      await expect(createProjectDialog.getByText(option.simLabel)).toBeVisible()
      if (option.fsuipc.click) {
        await fsuipcCheckbox.check()
      }

      if (option.prosim.click) {
        await prosimCheckbox.check()
      }

      for (const aircraft of option.aircraft ?? []) {
        const badgeLabel = `${aircraft.Vendor} - ${aircraft.Name}`
        const aircraftOption = createProjectDialog.getByText(badgeLabel)
        await expect(aircraftOption).toBeVisible()
      }

      if (option.aircraft?.length === 0) {
        const noAircraftOptionHint = createProjectDialog.getByText(
          "Aircraft selection is not supported for this sim.",
        )
        await expect(noAircraftOptionHint).toBeVisible()
      }

      await createButton.click()
      await expect(createProjectDialog).not.toBeVisible()
      const postedCommands =
        await dashboardPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!.pop()

      expect(lastCommand.key).toEqual("CommandMainMenu")
      expect(lastCommand.payload.action).toEqual("file.new")
      expect(lastCommand.payload.options.project.Name).toEqual(option.name)
      expect(lastCommand.payload.options.project.Sim).toEqual(option.value)
      expect(lastCommand.payload.options.project.Features.FSUIPC).toEqual(
        option.fsuipc.use,
      )
      expect(lastCommand.payload.options.project.Features.ProSim).toEqual(
        option.prosim.use,
      )

      if (option.aircraft.length > 0) {
        expect(lastCommand.payload.options.project.Aircraft).toEqual(
          option.aircraft,
        )
      }
    }
  })

  test("Reset feature checkboxes when changing simulator", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const fsuipcCheckbox = createProjectDialog.getByLabel("FSUIPC")
    const prosimCheckbox = createProjectDialog.getByLabel("ProSim")
    const projectNameInput = createProjectDialog.getByLabel("Project Name")

    await createProjectButton.click()
    await projectNameInput.fill("Test Reset Features")

    // Select MSFS and enable both features
    const msfsOption = createProjectDialog.getByRole("radio", {
      name: "msfs",
    })
    await msfsOption.click()
    await fsuipcCheckbox.check()
    await prosimCheckbox.check()

    expect(await fsuipcCheckbox.isChecked()).toBeTruthy()
    expect(await prosimCheckbox.isChecked()).toBeTruthy()

    // Change to X-Plane and verify both features are disabled
    const p3dOption = createProjectDialog.getByRole("radio", {
      name: "p3d",
    })
    await p3dOption.click()
    expect(await prosimCheckbox.isChecked()).toBeFalsy()

    // Change back to MSFS and verify both features are disabled
    await msfsOption.click()
    expect(await fsuipcCheckbox.isChecked()).toBeFalsy()
    expect(await prosimCheckbox.isChecked()).toBeFalsy()
  })

  test("NVAN feature is available for every simulator and kept when changing simulator", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")
    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const nvanCheckbox = createProjectDialog.getByLabel("NVAN")
    const projectNameInput = createProjectDialog.getByLabel("Project Name")

    await createProjectButton.click()
    await projectNameInput.fill("X-Plane with NVAN")

    await test.step("Enable NVAN for X-Plane", async () => {
      await createProjectDialog.getByRole("radio", { name: "xplane" }).click()
      await nvanCheckbox.check()
      await expect(nvanCheckbox).toBeChecked()
    })

    await test.step("NVAN stays enabled after switching simulator", async () => {
      await createProjectDialog.getByRole("radio", { name: "fsx" }).click()
      await expect(nvanCheckbox).toBeChecked()
      await createProjectDialog.getByRole("radio", { name: "xplane" }).click()
      await expect(nvanCheckbox).toBeChecked()
    })

    await test.step("NVAN feature is saved with the project", async () => {
      await createProjectDialog.getByRole("button", { name: "Create" }).click()
      await expect(createProjectDialog).not.toBeVisible()
      const postedCommands =
        await dashboardPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!.pop()
      expect(lastCommand.payload.options.project.Sim).toEqual("xplane")
      expect(lastCommand.payload.options.project.Features.Nvan).toEqual(true)
    })
  })

  test("Dont allow new project without a name", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()

    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const projectNameInput = createProjectDialog.getByLabel("Project Name")
    const createButton = createProjectDialog.getByRole("button", {
      name: "Create",
    })

    await createProjectButton.click()
    await projectNameInput.fill("")
    await createButton.click()

    // The dialog is still open
    await expect(createProjectDialog).toBeVisible()

    // Error message is shown
    const errorMessage = createProjectDialog.getByTestId(
      "form-project-name-error",
    )
    await expect(errorMessage).toBeVisible()

    await projectNameInput.fill("Valid Name")
    await expect(errorMessage).not.toBeVisible()

    // Now the form can submit and dialog is closed
    await createButton.click()
    await expect(createProjectDialog).not.toBeVisible()
  })

  test("Edit current project settings", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const currentProjectCard = page.getByTestId("project-card")
    const projectContextMenu = currentProjectCard.getByRole("button", {
      name: "Open menu",
    })
    await projectContextMenu.click()

    const settingsMenuItem = page.getByRole("menuitem", { name: "Settings" })
    await expect(settingsMenuItem).toBeVisible()
    settingsMenuItem.click()

    const editProjectDialog = page.getByRole("dialog", {
      name: "Edit Project",
    })
    await expect(editProjectDialog).toBeVisible()
  })

  test("Ensure browser suggestions are disabled for project name", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()

    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const projectNameInput = createProjectDialog.getByLabel("Project Name")

    // open settings modal
    await createProjectButton.click()

    await expect(projectNameInput).toHaveAttribute("autocomplete", "off")
  })

  test("Using [space] and [del] work when on top of config list view", async ({
    configListPage,
    page,
  }) => {
    // https://github.com/MobiFlight/MobiFlight-Connector/issues/2448
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const FileMenu = page
      .getByRole("menubar")
      .getByRole("menuitem", { name: "File" })
    await expect(FileMenu).toBeVisible()
    await FileMenu.click()
    const NewMenuItem = page.getByRole("menuitem", { name: "New" })
    await expect(NewMenuItem).toBeVisible()
    await NewMenuItem.click()

    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    await expect(createProjectDialog).toBeVisible()

    const projectNameInput = createProjectDialog.getByLabel("Project Name")
    await projectNameInput.fill("Test Project With Space")

    await expect(projectNameInput).toHaveValue("Test Project With Space")
    await projectNameInput.press("Backspace")
    await projectNameInput.press("Backspace")
    await projectNameInput.press("Backspace")
    await projectNameInput.press("Backspace")
    await projectNameInput.press("Backspace")

    await expect(projectNameInput).toHaveValue("Test Project With ")
  })

  test("Verify aircraft list is sorted alphabetically by name then vendor", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await page.route(
      "*/**/presets/msfs2020_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: msfsPresetsResponse })
      },
    )
    await page.route(
      "*/**/presets/xplane_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: xplanePresetsResponse })
      },
    )

    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const projectNameInput = createProjectDialog.getByLabel("Project Name")
    await createProjectButton.click()
    await projectNameInput.fill("Aircraft sort test")

    // verify badges are showing
    const msGenericBadge = createProjectDialog.getByText("Microsoft - Generic")
    await expect(msGenericBadge).toBeVisible()

    const editAircraftButton = createProjectDialog.getByRole("button", {
      name: "Edit aircraft list",
    })
    await editAircraftButton.click()

    const projectAircraftDialog = page.getByTestId("project-aircraft-drawer")
    await expect(projectAircraftDialog).toBeVisible()

    // Find the list of available aircraft on the page
    const availableAircraftList = page.locator(
      '[data-testid="available-aircraft-list"] [role="option"]',
    )
    await expect(availableAircraftList.first()).toBeVisible()

    // Get the list of every aircraft in the list and pull out the name and vendor.
    const items = await availableAircraftList.evaluateAll((aircraftEntry) =>
      aircraftEntry.map((element) => ({
        name: (element.getAttribute("data-aircraft-name") || "").trim(),
        vendor: (element.getAttribute("data-aircraft-vendor") || "").trim(),
      })),
    )

    // Sort the entries by name and then vendor and compare to the original list to ensure they are sorted correctly.
    // The [...items] is necessary to create a new array that's sorted, instead of sorting the original items array.
    const sorted = [...items]
      .sort((a, b) => a.vendor.localeCompare(b.vendor || "") || 0)
      .sort((a, b) => a.name.localeCompare(b.name || "") || 0)

    expect(items).toEqual(sorted)
  })

  test("Edit aircraft list selection", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await page.route(
      "*/**/presets/msfs2020_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: msfsPresetsResponse })
      },
    )
    await page.route(
      "*/**/presets/xplane_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: xplanePresetsResponse })
      },
    )

    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const projectNameInput = createProjectDialog.getByLabel("Project Name")
    await createProjectButton.click()
    await projectNameInput.fill("Aircraft selection test")

    // verify badges are showing
    const msGenericBadge = createProjectDialog.getByText("Microsoft - Generic")
    await expect(msGenericBadge).toBeVisible()

    const editAircraftButton = createProjectDialog.getByRole("button", {
      name: "Edit aircraft list",
    })
    await editAircraftButton.click()

    const projectAircraftDialog = page.getByTestId("project-aircraft-drawer")
    await expect(projectAircraftDialog).toBeVisible()

    const selectedAircraftList = projectAircraftDialog.getByRole("listbox", {
      name: "Selected Aircraft",
    })
    const availableAircraftList = projectAircraftDialog.getByRole("listbox", {
      name: "Available Aircraft",
    })
    const selectedAircraftOptions = selectedAircraftList.getByRole("option")
    const availableAircraftOptions = availableAircraftList.getByRole("option")

    // Verify initial state of aircraft lists
    await expect(selectedAircraftList).toBeVisible()
    await expect(availableAircraftList).toBeVisible()
    await expect(selectedAircraftOptions).toHaveCount(1)
    await expect(availableAircraftOptions).toHaveCount(2)

    // Verify clicking on an available aircraft option adds it to the selected list
    await availableAircraftOptions.first().click()
    await expect(selectedAircraftOptions).toHaveCount(2)
    await expect(availableAircraftOptions).toHaveCount(1)
    await availableAircraftOptions.first().click()
    await expect(selectedAircraftOptions).toHaveCount(3)
    await expect(availableAircraftOptions).toHaveCount(0)
    // and a message is displayed
    await expect(
      projectAircraftDialog.getByText("No aircraft available.", {
        exact: true,
      }),
    ).toBeVisible()

    // Verify clicking on a selected aircraft option removes it from the selected list
    await selectedAircraftOptions.first().click()
    await expect(selectedAircraftOptions).toHaveCount(2)
    await expect(availableAircraftOptions).toHaveCount(1)

    await selectedAircraftOptions.first().click()
    await expect(selectedAircraftOptions).toHaveCount(1)
    await expect(availableAircraftOptions).toHaveCount(2)

    await selectedAircraftOptions.first().click()
    await expect(selectedAircraftOptions).toHaveCount(0)
    await expect(availableAircraftOptions).toHaveCount(3)
    // and a message is displayed
    await expect(
      projectAircraftDialog.getByText(
        "No aircraft selected. No filter will apply. All presets will be available.",
        {
          exact: true,
        },
      ),
    ).toBeVisible()

    // Now re-add the first available aircraft
    // so that we can verify that the badge shows correct value
    await availableAircraftOptions.first().click()

    // Close drawer
    const goBackButton = page.getByRole("button", {
      name: "Go back",
    })

    await goBackButton.click()
    await expect(projectAircraftDialog).not.toBeVisible()

    await expect(msGenericBadge).not.toBeVisible()
    const c172Badge = createProjectDialog.getByText("Microsoft - C172")
    await expect(c172Badge).toBeVisible()

    // we don't check for correct project message
    // this is covered by the "Create new project in modal" test
  })

  test("Clicking on aircraft list checkbox only adds one aircraft at a time", async ({
    dashboardPage,
    page,
  }) => {
    // this was a bug because of two event handlers firing
    // https://github.com/MobiFlight/MobiFlight-Connector/issues/3085

    await dashboardPage.gotoPage()
    await page.route(
      "*/**/presets/msfs2020_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: msfsPresetsResponse })
      },
    )
    await page.route(
      "*/**/presets/xplane_hubhop_presets.json",
      async (route) => {
        await route.fulfill({ json: xplanePresetsResponse })
      },
    )

    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const editAircraftButton = createProjectDialog.getByRole("button", {
      name: "Edit aircraft list",
    })
    const projectAircraftDialog = page.getByTestId("project-aircraft-drawer")

    // create a new project with default aircraft selected
    await createProjectButton.click()
    await editAircraftButton.click()
    await expect(projectAircraftDialog).toBeVisible()

    const selectedAircraftList = projectAircraftDialog.getByRole("listbox", {
      name: "Selected Aircraft",
    })
    const availableAircraftList = projectAircraftDialog.getByRole("listbox", {
      name: "Available Aircraft",
    })
    const selectedAircraftOptions = selectedAircraftList.getByRole("option")
    const availableAircraftOptions = availableAircraftList.getByRole("option")

    // verify initial state
    await expect(selectedAircraftList).toBeVisible()
    await expect(availableAircraftList).toBeVisible()
    await expect(selectedAircraftOptions).toHaveCount(1)
    await expect(availableAircraftOptions).toHaveCount(2)

    // explicitly click on the checkbox of the first available aircraft option
    await availableAircraftOptions.first().getByRole("checkbox").click()

    // only one aircraft should be added to the selected list, and
    // the available list should be showing one less aircraft
    await expect(selectedAircraftOptions).toHaveCount(2)
    await expect(availableAircraftOptions).toHaveCount(1)

    // explicitly click on the checkbox of the first selected aircraft option
    await selectedAircraftOptions.first().getByRole("checkbox").click()

    // only one aircraft should be removed from the selected list, and
    // the available list should have one more aircraft
    await expect(selectedAircraftOptions).toHaveCount(1)
    await expect(availableAircraftOptions).toHaveCount(2)
  })

  test("Aircraft editor drawer closes only via Go Back button", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    const createProjectButton = page.getByRole("button", { name: "Project" })
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    const editAircraftButton = createProjectDialog.getByRole("button", {
      name: "Edit aircraft list",
    })
    const projectAircraftDialog = page.getByTestId("project-aircraft-drawer")

    // create a new project with default aircraft selected
    await createProjectButton.click()
    await editAircraftButton.click()
    await expect(projectAircraftDialog).toBeVisible()

    const goBackButton = page.getByRole("button", { name: "Go back" })
    await expect(goBackButton).toBeVisible()

    // Hitting Escape should not close the drawer
    await page.keyboard.press("Escape")
    await expect(goBackButton).toBeVisible()

    // Clicking outside the drawer should not close the drawer
    await page.mouse.click(0, 0)
    await expect(goBackButton).toBeVisible()

    // Clicking the Go Back button should close the drawer
    await goBackButton.click()
    await expect(goBackButton).not.toBeVisible()
    await expect(projectAircraftDialog).not.toBeVisible()
  })
  test("Create project dialog - Create and Cancel buttons are visible on small screens without scrolling", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await page.setViewportSize({ width: 803, height: 533 })
    await page
      .getByTestId("project-main-card")
      .getByRole("button", { name: "Project" })
      .click()
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    await expect(createProjectDialog).toBeVisible()
    const projectCreateButton = createProjectDialog.getByRole("button", {
      name: "Create",
    })
    const projectCancelButton = createProjectDialog.getByRole("button", {
      name: "Cancel",
    })
    // If overflow works correctly, the two buttons will be visible in the viewport.
    await expect(projectCreateButton).toBeInViewport()
    await expect(projectCancelButton).toBeInViewport()
  })

  test("Create project dialog - Aircraft settings are visible without scrolling at the default window size", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    // Close to the size of the frontend in the default MobiFlight window
    await page.setViewportSize({ width: 1008, height: 700 })
    await page
      .getByTestId("project-main-card")
      .getByRole("button", { name: "Project" })
      .click()
    const createProjectDialog = page.getByRole("dialog", {
      name: "Create New Project",
    })
    await expect(createProjectDialog).toBeVisible()

    // The aircraft are clipped by the scroll area if the dialog is too short
    const defaultAircraft = createProjectDialog.getByText("Microsoft - Generic")
    await expect(defaultAircraft).toBeInViewport({ ratio: 1 })
  })
})

test.describe("Project list view tests", () => {
  test("Confirm project list view content", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const recentProjectsList = page.getByTestId("recent-projects-list")
    await expect(recentProjectsList).toBeVisible()

    const projectItems = recentProjectsList.getByTestId("project-list-item")
    await expect(projectItems).toHaveCount(27)

    // First item is also active project
    const firstAndActiveProject = projectItems.nth(0)
    const secondProject = projectItems.nth(1)
    await expect(firstAndActiveProject).toBeVisible()

    await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")

    // Clicking on actuive project should not post a command
    await firstAndActiveProject.click()
    let postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()

    expect(postedCommands).toHaveLength(0)

    // Clicking on second project should post a command
    // so that backend can load the selected project
    await secondProject.click()

    postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands).toHaveLength(1)

    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandMainMenu")
    expect(lastCommand.payload.action).toEqual("file.recent")
    expect(lastCommand.payload.options.project).toEqual(
      dashboardPage.mobiFlightPage.getRecentProjects()[1],
    )

    // Verify we navigate to config route
    await firstAndActiveProject.getByRole("button").nth(1).click()
    await expect(page).toHaveURL(/.*\/config((\/|\?).*)?/)
  })

  test("Filter project list view", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const recentProjectsList = page.getByTestId("recent-projects-list")
    const filterBar = page.getByTestId("recent-projects-filter-bar")
    const filterAllButton = filterBar.getByRole("button", { name: "All" })
    const filterMsfsButton = filterBar.getByRole("button", {
      name: "Microsoft",
    })
    const filterXplaneButton = filterBar.getByRole("button", {
      name: "X-Plane",
    })
    const filterInput = filterBar.getByPlaceholder("Filter projects...")
    const projectItems = recentProjectsList.getByTestId("project-list-item")

    await expect(recentProjectsList).toBeVisible()
    await expect(projectItems).toHaveCount(27)

    // Filter MSFS
    await filterMsfsButton.click()
    await expect(projectItems).toHaveCount(25)

    // Filter X-Plane
    await filterXplaneButton.click()
    await expect(projectItems).toHaveCount(1)

    // Filter All
    await filterAllButton.click()
    await expect(projectItems).toHaveCount(27)

    // Text filter
    await filterInput.fill("new pro")
    await expect(projectItems).toHaveCount(6)
    for (let i = 0; i < 6; i++) {
      await expect(projectItems.nth(i)).toContainText("New Project")
    }
  })

  test("Remove projects from recent list", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()
    await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")

    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")

    await expect(recentProjectsList).toBeVisible()
    await expect(projectItems).toHaveCount(27)

    const secondProject = projectItems.nth(1)
    const removeButton = secondProject.getByRole("button", { name: "Remove" })
    await expect(removeButton).toBeVisible()
    await removeButton.click()

    const postedCommands =
      await dashboardPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandMainMenu")
    expect(lastCommand.payload.action).toEqual("virtual.recent.remove")
    expect(lastCommand.payload.index).toEqual(1)
  })

  test("Verify Error Boundary", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")

    await expect(recentProjectsList).toBeVisible()
    await expect(projectItems).toHaveCount(27)

    await dashboardPage.gotoPageAndTriggerError("project-main-card")
    await dashboardPage.mobiFlightPage.initWithTestData()

    await expect(projectItems).toHaveCount(0)

    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Double click on list item takes you to config page", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")

    await expect(recentProjectsList).toBeVisible()
    await projectItems.first().dblclick()

    await expect(page).toHaveURL(/.*\/config((\/|\?).*)?/)

    // Also test with unsaved changes
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    await expect(recentProjectsList).toBeVisible()

    // Simulate unsaved changes
    await dashboardPage.mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await projectItems.first().dblclick()

    // We should still navigate to project details
    await expect(page).toHaveURL(/.*\/config((\/|\?).*)?/)
  })

  test("Double click on different list item is ignored with pending changes", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")

    await expect(recentProjectsList).toBeVisible()

    // Simulate unsaved changes
    await dashboardPage.mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await projectItems.nth(1).dblclick()
    await expect(page).toHaveURL(/.*\/home((\/|\?).*)?/)
  })
})

test.describe("Pending changes dialog tests", () => {
  test("Confirm correct handling when changes are discarded", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()
    await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")

    const mobiFlightPage = dashboardPage.mobiFlightPage
    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")
    const secondProject = projectItems.nth(1)

    const confirmDialog = page.getByRole("dialog", {
      name: "Discard changes?",
    })

    const discardButton = confirmDialog.getByRole("button", {
      name: "Discard changes",
    })

    await mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await mobiFlightPage.clearTrackedCommands()

    await secondProject.click()
    await expect(confirmDialog).toBeVisible()

    await discardButton.click()
    await expect(confirmDialog).not.toBeVisible()

    const postedCommands = await mobiFlightPage.getTrackedCommands()
    expect(postedCommands).toHaveLength(1)

    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandMainMenu")
    expect(lastCommand.payload.action).toEqual("file.recent")
    expect(lastCommand.payload.options.project).toEqual(
      mobiFlightPage.getRecentProjects()[1],
    )
  })

  test("Confirm correct handling when navigation is cancelled", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()
    await dashboardPage.mobiFlightPage.trackCommand("CommandMainMenu")

    const mobiFlightPage = dashboardPage.mobiFlightPage
    const recentProjectsList = page.getByTestId("recent-projects-list")
    const projectItems = recentProjectsList.getByTestId("project-list-item")
    const secondProject = projectItems.nth(1)

    const confirmDialog = page.getByRole("dialog", {
      name: "Discard changes?",
    })

    const cancelButton = confirmDialog.getByRole("button", {
      name: "Keep editing",
    })

    await mobiFlightPage.updateProjectState({
      HasChanged: true,
      SaveStatus: "idle",
    })

    await mobiFlightPage.clearTrackedCommands()

    await secondProject.click()
    await expect(confirmDialog).toBeVisible()

    await cancelButton.click()
    await expect(confirmDialog).not.toBeVisible()

    const postedCommands = await mobiFlightPage.getTrackedCommands()
    expect(postedCommands).toHaveLength(0)

    await expect(page).toHaveURL(/.*\/home((\/|\?).*)?/)
  })

  test("Confirm shutdown command is sent when changes are discarded", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()

    const mobiFlightPage = dashboardPage.mobiFlightPage

    await mobiFlightPage.trackCommand("CommandShutdown")
    await mobiFlightPage.clearTrackedCommands()

    await mobiFlightPage.publishMessage({
      key: "ShutdownConfirmationRequested",
      payload: {},
    })

    const confirmDialog = page.getByRole("dialog", {
      name: "Discard changes?",
    })

    const discardButton = confirmDialog.getByRole("button", {
      name: "Discard changes",
    })

    await expect(confirmDialog).toBeVisible()

    await discardButton.click()

    await expect(confirmDialog).not.toBeVisible()

    const postedCommands = await mobiFlightPage.getTrackedCommands()

    expect(postedCommands).toHaveLength(1)

    const lastCommand = postedCommands!.pop()
    expect(lastCommand).toEqual({
      key: "CommandShutdown",
      payload: {
        action: "discardChanges",
      },
    })
  })

  test("Confirm shutdown is cancelled when user keeps editing", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()

    const mobiFlightPage = dashboardPage.mobiFlightPage

    await mobiFlightPage.trackCommand("CommandShutdown")
    await mobiFlightPage.clearTrackedCommands()

    await mobiFlightPage.publishMessage({
      key: "ShutdownConfirmationRequested",
      payload: {},
    })

    const confirmDialog = page.getByRole("dialog", {
      name: "Discard changes?",
    })

    const keepEditingButton = confirmDialog.getByRole("button", {
      name: "Keep editing",
    })

    await expect(confirmDialog).toBeVisible()

    await keepEditingButton.click()

    await expect(confirmDialog).not.toBeVisible()

    const postedCommands = await mobiFlightPage.getTrackedCommands()

    expect(postedCommands).toHaveLength(0)
  })
})

test.describe("Community Feed tests", () => {
  test("Confirm feed filter is working correctly", async ({
    dashboardPage,
    page,
  }) => {
    // For testing, we are able to point the feed to a custom url
    // This url is optionally defined in the environment variable VITE_FEED_REMOTE_BASE_URL
    // If not set, the frontend will default to "https://mobiflight.com/feed" as the base url for the feed
    // We have to make sure to use the same base url in the test when we mock the feed response,
    // otherwise the frontend will not use our mocked response and the test will fail
    const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
    const remoteFeedBaseUrl = (
      process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
    ).trim()

    await dashboardPage.disableDynamicFeed(remoteFeedBaseUrl)
    await dashboardPage.gotoPage()

    await expect(page.getByText("Community Feed")).toBeVisible()

    const feedFilter = page.getByTestId("community-feed-filter-bar")
    await expect(feedFilter).toBeVisible()

    const allFilterButton = page.getByRole("button", { name: "All" })
    const communityFilterButton = page.getByRole("button", {
      name: "Community",
    })
    const offersFilterButton = page.getByRole("button", { name: "Offers" })
    const eventsFilterButton = page.getByRole("button", { name: "Events" })
    const feedItems = page.getByTestId("community-feed-item")

    await expect(allFilterButton).toBeVisible()
    await expect(allFilterButton).toHaveCount(1)

    await expect(communityFilterButton).toBeVisible()
    await expect(communityFilterButton).toHaveCount(1)

    await expect(offersFilterButton).toBeVisible()
    await expect(offersFilterButton).toHaveCount(1)

    await expect(eventsFilterButton).toBeVisible()
    await expect(eventsFilterButton).toHaveCount(1)

    await expect(feedItems).toHaveCount(3)

    await communityFilterButton.click()
    await expect(feedItems).toHaveCount(2)

    await offersFilterButton.click()
    await expect(feedItems).toHaveCount(1)

    await eventsFilterButton.click()
    await expect(feedItems).toHaveCount(0)

    await allFilterButton.click()
    await expect(feedItems).toHaveCount(3)
  })

  test("Confirm fallback feed items are rendered correctly if dynamic feed is unavailable", async ({
    dashboardPage,
    page,
  }) => {
    // For testing, we are able to point the feed to a custom url
    // This url is optionally defined in the environment variable VITE_FEED_REMOTE_BASE_URL
    // If not set, the frontend will default to "https://mobiflight.com/feed" as the base url for the feed
    // We have to make sure to use the same base url in the test when we mock the feed response,
    // otherwise the frontend will not use our mocked response and the test will fail
    const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
    const remoteFeedBaseUrl = (
      process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
    ).trim()

    await dashboardPage.disableDynamicFeed(remoteFeedBaseUrl)
    await dashboardPage.gotoPage()

    const feedItems = page.getByTestId("community-feed-item")
    await expect(feedItems).toHaveCount(3)
  })

  test("Confirm dynamic feed items are rendered correctly", async ({
    dashboardPage,
    page,
  }) => {
    // For testing, we are able to point the feed to a custom url
    // This url is optionally defined in the environment variable VITE_FEED_REMOTE_BASE_URL
    // If not set, the frontend will default to "https://mobiflight.com/feed" as the base url for the feed
    // We have to make sure to use the same base url in the test when we mock the feed response,
    // otherwise the frontend will not use our mocked response and the test will fail
    const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
    const remoteFeedBaseUrl = (
      process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
    ).trim()

    const relativeFeedImageUrl = "/feed/test-image.jpg"
    const absoluteFeedImageUrl = `${remoteFeedBaseUrl}${relativeFeedImageUrl}`

    const absoluteFeedImageUrl2 = "https://example.com/test-image.jpg"
    const absoluteFeedImageUrl3 = "http://example.com/test-image.jpg"
    const absoluteFeedImageUrl4 = "//example.com/test-image.jpg"

    const communityPosts = [
      {
        title: "Dynamic Post 1",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: relativeFeedImageUrl, alt: "x" },
      },
      {
        title: "Dynamic Post 2",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: absoluteFeedImageUrl2, alt: "x" },
      },
      {
        title: "Dynamic Post 3",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: absoluteFeedImageUrl3, alt: "x" },
      },
      {
        title: "Dynamic Post 4",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: absoluteFeedImageUrl4, alt: "x" },
      },
    ]
    await dashboardPage.mockDynamicFeed(remoteFeedBaseUrl, communityPosts)
    await dashboardPage.gotoPage()

    const feedItems = page.getByTestId("community-feed-item")
    // 4 from dynamic feed + 3 fallback items
    await expect(feedItems).toHaveCount(7)
    await expect(feedItems.first()).toContainText("Dynamic Post 1")

    // dynamic feed is prepended to fallback feed
    // and relative image urls are resolved against the feed base url
    // and absolute image urls are untouched
    const img = page.locator('[data-testid="community-feed-item"] img').first()
    await expect(img).toBeVisible()
    await expect(img).toHaveAttribute("src", absoluteFeedImageUrl)

    const img2 = page.locator('[data-testid="community-feed-item"] img').nth(1)
    await expect(img2).toBeVisible()
    await expect(img2).toHaveAttribute("src", absoluteFeedImageUrl2)

    const img3 = page.locator('[data-testid="community-feed-item"] img').nth(2)
    await expect(img3).toBeVisible()
    await expect(img3).toHaveAttribute("src", absoluteFeedImageUrl3)

    const img4 = page.locator('[data-testid="community-feed-item"] img').nth(3)
    await expect(img4).toBeVisible()
    await expect(img4).toHaveAttribute("src", absoluteFeedImageUrl4)
  })

  test.describe("Community Feed remote fallback tests", () => {
    // For testing fallback behavior, we need to set the locale to Finnish, which is a non-core language
    // By testing we can confirm that the community feed would fallback to online English feed first if the localized feed is unavailable
    test.use({ locale: "fi-FI" })

    test("Uses English online feed if localized online feed is unavailable", async ({
      dashboardPage,
      page,
    }) => {
      const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
      const remoteFeedBaseUrl = (
        process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
      ).trim()
      // Mock the English online feed with a single post
      const englishFallbackPosts = [
        {
          title: "English Online Fallback Post",
          date: "2026-09-03",
          content: ["This was loaded from the English online feed."],
          tags: ["community"],
        },
      ]

      await dashboardPage.disableDynamicFeed(remoteFeedBaseUrl, "fi")
      await dashboardPage.mockDynamicFeed(
        remoteFeedBaseUrl,
        englishFallbackPosts,
        "en",
      )

      await dashboardPage.gotoPage()
      // Check that the English online fallback post is visible in the feed
      await expect(page.getByText("English Online Fallback Post")).toBeVisible()

      const feedItems = page.getByTestId("community-feed-item")
      await expect(feedItems.first()).toContainText(
        "English Online Fallback Post",
      )
    })
  })

  test("Confirm button links are working correctly", async ({
    dashboardPage,
    page,
  }) => {
    // For testing, we are able to point the feed to a custom url
    // This url is optionally defined in the environment variable VITE_FEED_REMOTE_BASE_URL
    // If not set, the frontend will default to "https://mobiflight.com/feed" as the base url for the feed
    // We have to make sure to use the same base url in the test when we mock the feed response,
    // otherwise the frontend will not use our mocked response and the test will fail
    const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
    const remoteFeedBaseUrl = (
      process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
    ).trim()

    await dashboardPage.disableDynamicFeed(remoteFeedBaseUrl)
    await dashboardPage.gotoPage()

    const feedItems = page.getByTestId("community-feed-item")
    await expect(feedItems).toHaveCount(3)
    const offerItem = feedItems.nth(2)
    const offerButton = offerItem.getByRole("button", {
      name: "Subscribe",
      exact: true,
    })
    await expect(offerButton).toBeVisible()

    await dashboardPage.mobiFlightPage.trackCommand("CommandOpenLinkInBrowser")
    await offerButton.click()

    const postedCommands =
      await dashboardPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandOpenLinkInBrowser")
    expect(lastCommand.payload.url).toEqual("https://mobiflight.com/newsletter")
  })

  test("Confirm thumbnails trigger the post action", async ({
    dashboardPage,
    page,
  }) => {
    // For testing, we are able to point the feed to a custom url
    // This url is optionally defined in the environment variable VITE_FEED_REMOTE_BASE_URL
    // If not set, the frontend will default to "https://mobiflight.com/feed" as the base url for the feed
    // We have to make sure to use the same base url in the test when we mock the feed response,
    // otherwise the frontend will not use our mocked response and the test will fail
    const remoteFeedDefaultBaseUrl = "https://mobiflight.com/feed"
    const remoteFeedBaseUrl = (
      process.env.VITE_FEED_REMOTE_BASE_URL ?? remoteFeedDefaultBaseUrl
    ).trim()

    const communityPosts = [
      {
        title: "Post with action",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: "/feed/test-image.jpg", alt: "x" },
        action: { title: "Read more", url: "https://mobiflight.com/action" },
      },
      {
        title: "Post without action",
        date: "2026-04-28",
        content: ["Hello"],
        tags: ["community"],
        media: { type: "image", src: "/feed/test-image.jpg", alt: "x" },
      },
    ]
    await dashboardPage.mockDynamicFeed(remoteFeedBaseUrl, communityPosts)
    await dashboardPage.gotoPage()

    const feedItems = page.getByTestId("community-feed-item")
    // 2 from dynamic feed + 3 fallback items
    await expect(feedItems).toHaveCount(5)

    await dashboardPage.mobiFlightPage.trackCommand("CommandOpenLinkInBrowser")

    // Clicking the thumbnail of a post with an action opens the action url
    await feedItems.nth(0).getByRole("img").click()

    let postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands).toHaveLength(1)
    expect(postedCommands![0].key).toEqual("CommandOpenLinkInBrowser")
    expect(postedCommands![0].payload.url).toEqual(
      "https://mobiflight.com/action",
    )

    // Clicking the thumbnail of a post without an action does nothing
    await dashboardPage.mobiFlightPage.clearTrackedCommands()
    await feedItems.nth(1).getByRole("img").click()

    postedCommands = await dashboardPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands).toHaveLength(0)
  })

  test("Confirm responsiveness small window size", async ({
    dashboardPage,
    page,
  }) => {
    await dashboardPage.gotoPage()
    await page.setViewportSize({ width: 500, height: 800 })

    const feedTitle = page.getByText("Community Feed")
    await expect(feedTitle).not.toBeVisible()

    const dashBoardNav = page.getByTestId("dashboard-nav")
    await expect(dashBoardNav).toBeVisible()

    const communityNavButton = dashBoardNav.getByRole("button", {
      name: "Community",
    })
    await expect(communityNavButton).toBeVisible()
    await expect(communityNavButton).toHaveCount(1)

    await communityNavButton.click()
    await expect(feedTitle).toBeVisible()
  })

  test("Verify Error Boundary", async ({ dashboardPage, page }) => {
    await dashboardPage.gotoPage()
    await dashboardPage.mobiFlightPage.initWithTestData()

    await expect(page.getByText("Community Feed")).toBeVisible()

    const feedFilter = page.getByTestId("community-feed-filter-bar")
    await expect(feedFilter).toBeVisible()

    await dashboardPage.gotoPageAndTriggerError("community-main-card")

    await expect(page.getByText("Community Feed")).not.toBeVisible()
    await expect(feedFilter).not.toBeVisible()

    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })
})
