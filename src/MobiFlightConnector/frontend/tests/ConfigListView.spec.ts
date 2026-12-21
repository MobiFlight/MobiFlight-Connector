import { test, expect } from "./fixtures"
import { ConfigFile, IConfigItem, Project } from "../src/types"
import { OutputConfigItem, RetriggerInputAction } from "../src/types/config"

test.describe("Confirm content and basic functions are working", () => {
  test("Confirm empty list view", async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithEmptyData()
    const noConfigsMessage = page.getByText(
      "This is a new configuration. Please add some items.",
    )
    await expect(noConfigsMessage).toBeVisible()

    const addOutputConfigButton = page.getByRole("button", {
      name: "Add Output Config",
    })
    const addInputConfigButton = page.getByRole("button", {
      name: "Add Input Config",
    })

    await expect(addOutputConfigButton).toBeVisible()
    await expect(addInputConfigButton).toBeVisible()

    // the filter toolbar is disabled because we don't have any items.
    await expect(
      page.getByRole("textbox", { name: "Filter items..." }),
    ).toBeDisabled()
  })

  test("Confirm populated list view", async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await expect(
      page.getByRole("cell", { name: "No results." }),
    ).not.toBeVisible()
  })

  test("Confirm active toggle is working", async ({ configListPage, page }) => {
    const backend = configListPage.mobiFlightPage

    await configListPage.gotoPage()
    await backend.initWithTestData()
    await backend.trackCommand("CommandConfigBulkAction")

    const row = page.locator("tbody tr").nth(1)
    const toggleSwitch = row.getByRole("switch")
    const guid = await row.getAttribute("dnd-itemid")

    if (!guid) {
      throw new Error("ConfigItem GUID not found")
    }

    await expect(toggleSwitch).toBeChecked()

    await toggleSwitch.click()

    await expect
      .poll(async () => {
        const commands = await backend.getTrackedCommands()
        return commands?.length ?? 0
      })
      .toBe(1)

    await configListPage.simulateConfigItemActiveState(guid, false)

    await expect(toggleSwitch).not.toBeChecked()

    await toggleSwitch.click()

    await expect
      .poll(async () => {
        const commands = await backend.getTrackedCommands()
        return commands?.length ?? 0
      })
      .toBe(2)

    await configListPage.simulateConfigItemActiveState(guid, true)

    await expect(toggleSwitch).toBeChecked()
  })

  test("Confirm edit function for name is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.setupConfigItemEditConfirmationResponse()
    await configListPage.mobiFlightPage.trackCommand("CommandUpdateConfigItem")

    const nameCell = page.getByRole("row", { name: "LED 1" }).first()

    // Click on the text span to enter edit mode
    await nameCell.getByText("LED 1").dblclick()

    // Now find the textbox that appears after clicking
    const inlineEdit = nameCell.getByRole("textbox")
    await inlineEdit.fill("LED 1245")

    // We confirm the change by pressing Enter
    await page.keyboard.press("Enter")

    // The value should now be updated
    await expect(page.getByRole("cell", { name: "LED 1245" })).toBeVisible()

    // verify that the correct command was sent to the backend
    let postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandUpdateConfigItem")
    expect(lastCommand.payload.change).toEqual("rename")
    expect((lastCommand.payload.item as IConfigItem).Name).toEqual("LED 1245")

    // Click on the text span to enter edit mode
    await nameCell.getByText("LED 1245").dblclick()
    await inlineEdit.fill("LED 9999")

    // We cancel the change by pressing Escape
    await page.keyboard.press("Escape")
    await expect(page.getByRole("cell", { name: "LED 1245" })).toBeVisible()

    postedCommands = await configListPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands?.length).toEqual(1)
  })

  test("Confirm status icons working", async ({ configListPage, page }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const PreconditionIcon = configListPage.getStatusIconInRow(
      "Precondition",
      1,
    )
    const TestIcon = configListPage.getStatusIconInRow("Test", 1)
    const ConfigRefIcon = configListPage.getStatusIconInRow("ConfigRef", 1)

    const SourceIcon = configListPage.getStatusIconInRow("Source", 1)
    const DeviceIcon = configListPage.getStatusIconInRow("Device", 1)
    const ModifierIcon = configListPage.getStatusIconInRow("Modifier", 1)

    const statusTests = [
      {
        status: { Precondition: "not satisfied" },
        icon: PreconditionIcon,
        toolTipText: "Precondition is not satisfied.",
        alwaysVisible: true,
      },
      {
        status: { Source: "SIMCONNECT_NOT_AVAILABLE" },
        icon: SourceIcon,
        toolTipText: "This config uses SimConnect,",
        alwaysVisible: false,
      },
      {
        status: { Source: "FSUIPC_NOT_AVAILABLE" },
        icon: SourceIcon,
        toolTipText: "This config uses FSUIPC,",
        alwaysVisible: false,
      },
      {
        status: { Source: "XPLANE_NOT_AVAILABLE" },
        icon: SourceIcon,
        toolTipText: "This config uses X-Plane,",
        alwaysVisible: false,
      },
      {
        status: { Source: "PROSIM_NOT_AVAILABLE" },
        icon: SourceIcon,
        toolTipText: "This config uses ProSim,",
        alwaysVisible: false,
      },
      {
        status: { Device: "NotConnected" },
        icon: DeviceIcon,
        toolTipText: "The device used in this config is not connected.",
        alwaysVisible: false,
      },
      {
        status: { Modifier: "Error" },
        icon: ModifierIcon,
        toolTipText: "A modifier is applied which has an error.",
        alwaysVisible: false,
      },
      {
        status: { Test: "Executing" },
        icon: TestIcon,
        toolTipText: "This config is currently being tested.",
        alwaysVisible: true,
      },
      {
        status: { ConfigRef: "Missing" },
        icon: ConfigRefIcon,
        toolTipText: "One or more referenced configs are missing.",
        alwaysVisible: true,
      },
    ]

    for (const test of statusTests) {
      if (test.alwaysVisible) {
        await expect(test.icon).toBeVisible()
        await expect(test.icon).toHaveAttribute("aria-disabled", "true")
      } else {
        await expect(test.icon).not.toBeVisible()
      }

      await configListPage.updateConfigItemStatus(0, test.status)
      await expect(test.icon).toBeVisible()
      await expect(test.icon).toHaveAttribute("aria-disabled", "false")
      await test.icon.hover()
      await expect(
        configListPage.mobiFlightPage.getTooltipByText(test.toolTipText),
      ).toBeVisible()
      await page.click("body")
      await page.waitForTimeout(500)

      const statusKey = Object.keys(test.status)[0]
      await configListPage.removeConfigItemStatus(0, statusKey)
    }
  })

  test("Confirm status icons are initialized correctly when status is not present", async ({
    configListPage,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const PreconditionIcon = configListPage.getStatusIconInRow(
      "Precondition",
      1,
    )
    const TestIcon = configListPage.getStatusIconInRow("Test", 1)
    const ConfigRefIcon = configListPage.getStatusIconInRow("ConfigRef", 1)

    const statusTests = [
      {
        status: { Precondition: "not satisfied" },
        icon: PreconditionIcon,
        toolTipText: "Precondition is not satisfied.",
        alwaysVisible: true,
      },
      {
        status: { Test: "Executing" },
        icon: TestIcon,
        toolTipText: "This config is currently being tested.",
        alwaysVisible: true,
      },
      {
        status: { ConfigRef: "Missing" },
        icon: ConfigRefIcon,
        toolTipText: "One or more referenced configs are missing.",
        alwaysVisible: true,
      },
    ]

    // enable icons one by one and verify
    for (const test of statusTests) {
      await configListPage.updateConfigItemStatus(0, test.status)
      await expect(test.icon).toBeVisible()
      await expect(test.icon).toHaveAttribute("aria-disabled", "false")
    }

    const configItem = configListPage.getConfigItemByIndex(0)
    delete configItem.Status
    await configListPage.configValueFullUpdate([configItem], 0)

    // all icons should be disabled now
    await expect(PreconditionIcon).toHaveAttribute("aria-disabled", "true")
    await expect(TestIcon).toHaveAttribute("aria-disabled", "true")
    await expect(ConfigRefIcon).toHaveAttribute("aria-disabled", "true")
  })

  test("Confirm add output config is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithEmptyData()
    await configListPage.mobiFlightPage.trackCommand("CommandAddConfigItem")

    const addOutputConfigButton = page.getByRole("button", {
      name: "Add Output Config",
    })
    await addOutputConfigButton.click()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandAddConfigItem")
    expect(lastCommand.payload.type).toEqual("OutputConfig")
    // without a selection the config is added at the end of the list
    expect(lastCommand.payload.insertAfterGuid).toBeUndefined()
  })

  test("Confirm add input config is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithEmptyData()
    await configListPage.mobiFlightPage.trackCommand("CommandAddConfigItem")

    const addInputConfigButton = page.getByRole("button", {
      name: "Add Input Config",
    })
    await addInputConfigButton.click()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandAddConfigItem")
    expect(lastCommand.payload.type).toEqual("InputConfig")
    // without a selection the config is added at the end of the list
    expect(lastCommand.payload.insertAfterGuid).toBeUndefined()
  })

  test("Confirm add config inserts after the last selected config", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandAddConfigItem")

    const testProject = await configListPage.mobiFlightPage.getTestProjectData()
    const configItems = testProject.ConfigFiles[0].ConfigItems
    const selectionButton = page.getByRole("button", { name: "rows selected" })

    await test.step("Add output config after a single selected config", async () => {
      await page.getByRole("row").nth(2).click()
      await expect(selectionButton).toHaveText("1 rows selected")
      await page.getByRole("button", { name: "Add Output Config" }).click()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!.pop()
      expect(lastCommand.payload.type).toEqual("OutputConfig")
      expect(lastCommand.payload.insertAfterGuid).toEqual(configItems[1].GUID)
    })

    await test.step("Add input config after the last of several selected configs", async () => {
      // the position in the list counts, not the order of selection
      await page.getByRole("row").nth(3).click()
      await page.keyboard.down("Shift")
      await page.getByRole("row").nth(1).click()
      await page.keyboard.up("Shift")
      await expect(selectionButton).toHaveText("3 rows selected")
      await page.getByRole("button", { name: "Add Input Config" }).click()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      const lastCommand = postedCommands!.pop()
      expect(lastCommand.payload.type).toEqual("InputConfig")
      expect(lastCommand.payload.insertAfterGuid).toEqual(configItems[2].GUID)
    })
  })
  test("Duplicated input config item is selected", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData("inputaction")

    const originalRow = configListPage.getConfigItemRow(1)
    await originalRow.getByRole("button", { name: "Open menu" }).first().click()

    const contextMenu = page.getByTestId("config-item-context-menu")
    await expect(contextMenu).toBeVisible()
    await contextMenu.getByRole("menuitem", { name: "Duplicate" }).click()

    // Simulate the backend response after duplicating the item.

    await configListPage.duplicateConfigItem(0, "inputaction")
    await page.mouse.move(0, 0)
    await page
      .getByTestId("configwizard-dialog-footer")
      .getByRole("button", { name: "Close" })
      .click()
    const duplicatedRow = configListPage.getConfigItemRow(2)
    await expect(duplicatedRow).toHaveAttribute("data-state", "selected")
  })

  test("Deleting one selected config uses CommandConfigBulkAction", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    // Select a single config item.
    await page.locator("tbody tr").first().click()

    // Delete the selected item.
    await page.keyboard.press("Delete")

    await expect
      .poll(async () => {
        const commands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        return commands?.length ?? 0
      })
      .toBe(1)

    const commands = await configListPage.mobiFlightPage.getTrackedCommands()

    const command = commands![0]

    expect(command.key).toBe("CommandConfigBulkAction")
    expect(command.payload.action).toBe("delete")
    expect(command.payload.items).toHaveLength(1)
  })
  test("Deleting multiple selected configs uses CommandConfigBulkAction", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const rows = page.locator("tbody tr")

    // Select two different config items.
    await rows.nth(0).click()

    await page.keyboard.down("Control")
    await rows.nth(1).click()
    await page.keyboard.up("Control")

    // Delete both selected items.
    await page.keyboard.press("Delete")

    await expect
      .poll(async () => {
        const commands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        return commands?.length ?? 0
      })
      .toBe(1)

    const commands = await configListPage.mobiFlightPage.getTrackedCommands()

    const command = commands![0]

    expect(command.key).toBe("CommandConfigBulkAction")
    expect(command.payload.action).toBe("delete")
    expect(command.payload.items).toHaveLength(2)
  })
})

test.describe("Verify Error Boundary", () => {
  test("Verify Error Boundary project panel", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const projectPanel = page.getByTestId("project-panel")
    await expect(projectPanel).toBeVisible()

    await configListPage.gotoPageAndTriggerError("project-panel")

    await expect(projectPanel).not.toBeVisible()
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })

  test("Verify Error Boundary config item table", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const configItemTable = page.getByTestId("config-item-table")
    await expect(configItemTable).toBeVisible()

    await configListPage.gotoPageAndTriggerError("config-item-table")

    await expect(configItemTable).not.toBeVisible()
    const errorFallback = page.getByTestId("error-fallback")
    await expect(errorFallback).toBeVisible()
    await expect(errorFallback).toContainText("Ooops... something went wrong!")
  })
})

test.describe("Drag and drop tests", () => {
  test("Confirm single drag n drop is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")
    await page.getByRole("row").nth(1).getByRole("button").first().hover()
    await page.mouse.down()
    await page.mouse.move(10, 10)
    await page
      .getByRole("row", { name: "ShiftRegister" })
      .getByRole("button")
      .first()
      .hover()
    await page.mouse.up()
    await expect(page.getByRole("row").nth(6)).toContainText("7-Segment")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandResortConfigItem")
    expect(lastCommand.payload.items.length).toEqual(1)
    expect(lastCommand.payload.items[0].Name).toEqual("7-Segment")
    expect(lastCommand.payload.newIndex).toEqual(5)
  })

  test("Confirm multi drag n drop is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstRow = page.getByRole("row").nth(1)
    const thirdRow = page.getByRole("row").nth(3)
    const fifthRow = page.getByRole("row").nth(5)

    // select the first row
    await firstRow.click()
    await page.keyboard.down("Control")
    // add the third row to the selection
    await thirdRow.click()
    // let go of Control key otherwise drag n drop does not activate
    await page.keyboard.up("Control")

    // activate drag and drop after fifth
    const dragHandle = thirdRow.getByRole("button").first()
    await dragHandle.hover()
    await page.mouse.down()
    // (10, 10) is outside the table, so the small overlay is shown
    await page.mouse.move(10, 10)
    await expect(
      page.getByTestId("config-item-drag-overlay-outside-table"),
    ).toBeVisible()

    await fifthRow.getByRole("button").first().hover()
    await page.mouse.up()

    await expect(page.getByRole("row").nth(5)).toContainText("7-Segment")
    await expect(page.getByRole("row").nth(6)).toContainText("Servo")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandResortConfigItem")
    expect(lastCommand.payload.items.length).toEqual(2)
    expect(lastCommand.payload.items[0].Name).toEqual("7-Segment")
    expect(lastCommand.payload.items[1].Name).toEqual("Servo")
    expect(lastCommand.payload.newIndex).toEqual(4)
  })

  test("Confirm multi drag n drop across tabs is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstRow = page.getByRole("row").nth(1)
    const thirdRow = page.getByRole("row").nth(3)
    const secondTab = page.getByRole("tab").nth(1)

    // select the first row
    await firstRow.click()
    await page.keyboard.down("Control")
    // add the third row to the selection
    await thirdRow.click()
    await page.keyboard.up("Control")

    // activate drag by hovering over drag handle
    const dragHandle = thirdRow.getByRole("button").first()
    await dragHandle.hover()
    await page.mouse.down()
    // (10, 10) is outside the table, so the small overlay is shown
    await page.mouse.move(10, 10)
    await expect(
      page.getByTestId("config-item-drag-overlay-outside-table"),
    ).toBeVisible()

    // without the second mouse move
    // the hover won't trigger on the tab
    await page.mouse.move(10, 20)

    // drag over to the second tab to trigger cross-config move
    await secondTab.hover()

    // wait for the overlay to appear
    await expect(
      page.getByTestId("config-item-drag-overlay-outside-table"),
    ).toBeVisible()

    // ensure the tab switch has completed
    await expect(secondTab).toHaveAttribute("aria-selected", "true")

    // drop at the top of the table in the second tab
    const tableBody = (await page.getByRole("rowgroup").nth(1).boundingBox())!
    await page.mouse.move(tableBody.x + 200, tableBody.y + 10, { steps: 5 })
    await expect(
      page.getByTestId("config-item-drag-overlay-inside-table"),
    ).toBeVisible()
    await page.mouse.move(tableBody.x + 210, tableBody.y + 12)
    await page.mouse.up()

    // verify the items moved to the second tab
    // Note: You'll need to verify the actual items based on your test data structure
    // This assumes the second tab now shows the moved items
    await expect(page.getByRole("row").nth(1)).toContainText("7-Segment")
    await expect(page.getByRole("row").nth(2)).toContainText("Servo")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandResortConfigItem")
    expect(lastCommand.payload.items.length).toEqual(2)
    expect(lastCommand.payload.items[0].Name).toEqual("7-Segment")
    expect(lastCommand.payload.items[1].Name).toEqual("Servo")
    expect(lastCommand.payload.sourceFileIndex).toEqual(0) // Original tab
    expect(lastCommand.payload.targetFileIndex).toEqual(1) // Second tab
    expect(lastCommand.payload.newIndex).toEqual(0) // Dropped at top of second tab
  })

  test("Confirm drag cancel is working on same tab", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstRow = page.getByRole("row").nth(1)
    const thirdRow = page.getByRole("row").nth(3)
    const fifthRow = page.getByRole("row").nth(5)

    // select the first row
    await firstRow.click()
    await page.keyboard.down("Control")
    // add the third row to the selection
    await thirdRow.click()

    // activate drag
    const dragHandle = thirdRow.getByRole("button").first()
    await dragHandle.hover()
    await page.mouse.down()

    // and move after fifth
    await fifthRow.getByRole("button").first().hover()

    // but cancel by pressing Escape
    await page.keyboard.press("Escape")

    await expect(firstRow).toContainText("7-Segment")
    await expect(thirdRow).toContainText("Servo")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands?.length ?? 0).toEqual(0)
  })

  test("Confirm drag cancel is working on different tab", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstRow = page.getByRole("row").nth(1)
    const thirdRow = page.getByRole("row").nth(3)

    const secondTab = page.getByRole("tab").nth(1)

    // select the first row
    await firstRow.click()
    await page.keyboard.down("Control")
    // add the third row to the selection
    await thirdRow.click()

    // activate drag and drop after fifth
    const dragHandle = thirdRow.getByRole("button").first()
    await dragHandle.hover()
    await page.mouse.down()
    await secondTab.hover()
    await page.waitForTimeout(500)

    // but cancel by pressing Escape
    await page.keyboard.press("Escape")
    await expect(page.getByRole("row").nth(1)).toContainText("7-Segment")
    await expect(page.getByRole("row").nth(3)).toContainText("Servo")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    expect(postedCommands?.length ?? 0).toEqual(0)
  })

  test("Confirm drag n drop is working with filter active", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstRow = page.getByRole("row").nth(1)
    const secondTab = page.getByRole("tab").nth(1)

    await configListPage.filterByText("7-Segment")
    // only one row should be visible now
    await expect(page.getByRole("row")).toHaveCount(2)

    // select the first row
    await firstRow.click()

    // activate drag and drop
    const dragHandle = firstRow.getByRole("button").first()
    const placeholder = page.getByText("Drop here to add new items")

    await dragHandle.hover()
    await page.mouse.down()
    // move the mouse to start the drag
    await page.mouse.move(10, 10)

    // with active drag, the UI updates
    await expect(firstRow).not.toBeVisible()
    await expect(placeholder).toBeVisible()

    // drag over to the second tab to trigger cross-config move
    await secondTab.hover()

    // wait for the overlay to appear
    await expect(
      page.getByTestId("config-item-drag-overlay-outside-table"),
    ).toBeVisible()

    await secondTab.hover({ position: { x: 10, y: 10 } })

    // ensure the tab switch has completed
    await expect(secondTab).toHaveAttribute("aria-selected", "true")

    await expect(placeholder).toBeVisible()
    await placeholder.hover()
    await page.mouse.up()

    // verify the items moved to the second tab
    await expect(page.getByRole("row").nth(1)).toContainText("7-Segment")
  })

  test("Confirm drag n drop is prevented if clicking inside an editable element", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const nameCellLabel = "7-Segment"
    const row = page.getByRole("row", { name: nameCellLabel }).first()
    const nameCell = row.getByText(nameCellLabel).first()

    // Click on the text span to enter edit mode
    await nameCell.dblclick()

    // Now find the textbox that appears after clicking
    const inlineEdit = row.getByRole("textbox")
    await expect(inlineEdit).toBeVisible()

    const otherRow = page
      .getByRole("row", { name: "ShiftRegister" })
      .getByRole("button")
      .first()

    // Start the drag inside the inline edit textbox
    // this should not trigger drag n drop
    // and the item should not move
    await inlineEdit.hover()
    await page.mouse.down()
    await page.mouse.move(10, 10)
    await otherRow.hover()
    await page.mouse.up()

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()

    // No commands should have been posted
    expect(postedCommands).toHaveLength(0)
  })

  test("Confirm quickly passing over another tab keeps the item in its tab", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const firstTab = page.getByRole("tab").nth(0)
    const secondTab = page.getByRole("tab").nth(1)
    const dragHandle = page.getByRole("row").nth(1).getByRole("button").first()
    const dropTarget = page.getByRole("row", { name: "ShiftRegister" })
    const insideOverlay = page.getByTestId(
      "config-item-drag-overlay-inside-table",
    )
    const outsideOverlay = page.getByTestId(
      "config-item-drag-overlay-outside-table",
    )

    // read the positions before the drag because rows move during it
    const tabBox = (await secondTab.boundingBox())!
    const tabCenterX = tabBox.x + tabBox.width / 2
    const tabCenterY = tabBox.y + tabBox.height / 2
    const dropBox = (await dropTarget.boundingBox())!
    const dropX = dropBox.x + 200
    const dropY = dropBox.y + dropBox.height / 2
    const outsideRight = page.viewportSize()!.width + 40

    // Act
    await test.step("Drag the first row up and out of the window, crossing the second tab", async () => {
      await dragHandle.hover()
      await page.mouse.down()
      await page.mouse.move(10, 10)
      await page.mouse.move(10, 20)
      await expect(outsideOverlay).toBeVisible()
      await page.mouse.move(tabCenterX, tabCenterY)
      await page.mouse.move(tabCenterX + 2, tabCenterY)
      // the tab must really be hovered, otherwise this test proves nothing
      await expect(secondTab.getByRole("button").first()).toContainClass(
        "bg-muted",
      )
      // leave the window before the tab opens
      await page.mouse.move(tabCenterX, -40)
    })

    await test.step("Come back and drop on a row of the first tab", async () => {
      // go around outside so that the pointer does not cross the first tab
      await page.mouse.move(outsideRight, -40)
      await page.mouse.move(outsideRight, dropY)
      await page.mouse.move(dropX, dropY, { steps: 5 })
      await expect(insideOverlay).toBeVisible()
      // the second mouse move updates the target after the rows shifted
      await page.mouse.move(dropX + 10, dropY + 2)
      await page.mouse.up()
    })

    // Assert
    await expect(firstTab).toHaveAttribute("aria-selected", "true")
    await expect(page.getByRole("row").nth(6)).toContainText("7-Segment")

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.payload.sourceFileIndex).toEqual(0)
    expect(lastCommand.payload.targetFileIndex).toEqual(0)
    expect(lastCommand.payload.newIndex).toEqual(5)

    // the item must not be in the second tab
    await secondTab.getByRole("button").first().click()
    await expect(secondTab).toHaveAttribute("aria-selected", "true")
    await expect(page.getByRole("row", { name: "7-Segment" })).toHaveCount(0)
  })

  test("Confirm dropping on a third tab does not duplicate the item", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandResortConfigItem")

    const secondTab = page.getByRole("tab").nth(1)
    const thirdTab = page.getByRole("tab").nth(2)
    const draggedRow = page.getByRole("row", { name: "7-Segment" })
    const dragHandle = page.getByRole("row").nth(1).getByRole("button").first()

    // Act
    await test.step("Rest on the second tab until it opens", async () => {
      await dragHandle.hover()
      await page.mouse.down()
      await page.mouse.move(10, 10)
      await page.mouse.move(10, 20)
      await secondTab.hover()
      await expect(secondTab).toHaveAttribute("aria-selected", "true")
    })

    await test.step("Drop on the third tab before it opens", async () => {
      await thirdTab.hover()
      await page.mouse.up()
    })

    // Assert
    await secondTab.getByRole("button").first().click()
    await expect(secondTab).toHaveAttribute("aria-selected", "true")
    await expect(draggedRow).toHaveCount(0)

    await thirdTab.getByRole("button").first().click()
    await expect(thirdTab).toHaveAttribute("aria-selected", "true")
    await expect(draggedRow).toHaveCount(1)

    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.payload.sourceFileIndex).toEqual(0)
    expect(lastCommand.payload.targetFileIndex).toEqual(2)
  })

  test("Confirm the drag overlay follows the pointer right after crossing the table edge", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const tableHeader = page.getByRole("rowgroup").nth(0)
    const firstRow = page.getByRole("row").nth(1)
    const dragHandle = page.getByRole("row").nth(3).getByRole("button").first()
    const insideOverlay = page.getByTestId(
      "config-item-drag-overlay-inside-table",
    )
    const outsideOverlay = page.getByTestId(
      "config-item-drag-overlay-outside-table",
    )

    const headerBox = (await tableHeader.boundingBox())!
    const rowBox = (await firstRow.boundingBox())!
    const handleBox = (await dragHandle.boundingBox())!
    const outsideX = 500
    const outsideY = headerBox.y - 25
    const insideX = 300
    const insideY = rowBox.y + rowBox.height / 2

    // each check waits for the overlay without moving the pointer again
    const overlayLeft = async (overlay: typeof insideOverlay) =>
      (await overlay.boundingBox())?.x ?? -1

    // Act
    await test.step("Start dragging a row", async () => {
      await page.mouse.move(handleBox.x + 5, handleBox.y + 5)
      await page.mouse.down()
      await page.mouse.move(handleBox.x + 5, handleBox.y + 20, { steps: 3 })
      await expect(insideOverlay).toBeVisible()
    })

    // Assert
    await test.step("Leave the table in one move and stop", async () => {
      await page.mouse.move(outsideX, outsideY)
      await expect(outsideOverlay).toBeVisible()
      // the overlay must not stay stuck at the left edge of the table
      await expect
        .poll(() => overlayLeft(outsideOverlay))
        .toBeCloseTo(outsideX, 0)
    })

    await test.step("Enter the table in one move and stop", async () => {
      await page.mouse.move(insideX, insideY)
      await expect(insideOverlay).toBeVisible()
      // inside the table the overlay is aligned with the rows again
      await expect
        .poll(() => overlayLeft(insideOverlay))
        .toBeCloseTo(rowBox.x, 0)
    })

    await page.mouse.up()
  })
})

test.describe("Drag and drop near the table edges", () => {
  // A short window, so that the list can scroll
  test.use({ viewport: { width: 1280, height: 560 } })

  test("Confirm leaving the scrolled table at the top stops scrolling and shows the small overlay", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const scrollContainer = page.locator("[data-table-scroll-container]")
    const outsideOverlay = page.getByTestId(
      "config-item-drag-overlay-outside-table",
    )
    const headerBox = (await page.getByRole("rowgroup").nth(0).boundingBox())!
    const containerBox = (await scrollContainer.boundingBox())!
    const scrollTop = () => scrollContainer.evaluate((e) => e.scrollTop)

    await page.mouse.move(600, containerBox.y + containerBox.height / 2)
    await page.mouse.wheel(0, 5000)
    await expect.poll(scrollTop).toBeGreaterThan(0)

    const rows = page.getByRole("row")
    const lastRow = rows.nth((await rows.count()) - 2)
    const handleBox = (await lastRow.getByRole("button").first().boundingBox())!

    // Act
    await test.step("Drag a row up to the toolbar above the table", async () => {
      await page.mouse.move(handleBox.x + 5, handleBox.y + 5)
      await page.mouse.down()
      await page.mouse.move(handleBox.x + 5, handleBox.y + 20, { steps: 3 })
      await page.mouse.move(400, headerBox.y - 25, { steps: 10 })
    })

    // Assert
    await expect(outsideOverlay).toBeVisible()
    // the list stopped scrolling instead of scrolling all the way to the top
    expect(await scrollTop()).toBeGreaterThan(0)

    await page.mouse.up()
  })

  test("Confirm dragging below the table keeps scrolling the list without moving the page", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const scrollContainer = page.locator("[data-table-scroll-container]")
    const insideOverlay = page.getByTestId(
      "config-item-drag-overlay-inside-table",
    )
    const containerBox = (await scrollContainer.boundingBox())!
    const handleBox = (await page
      .getByRole("row")
      .nth(2)
      .getByRole("button")
      .first()
      .boundingBox())!
    const belowTableY = containerBox.y + containerBox.height + 20

    // Act
    await test.step("Drag a row below the table", async () => {
      await page.mouse.move(handleBox.x + 5, handleBox.y + 5)
      await page.mouse.down()
      await page.mouse.move(handleBox.x + 5, handleBox.y + 20, { steps: 3 })
      await page.mouse.move(handleBox.x + 5, belowTableY, { steps: 8 })
    })

    // Assert
    // still inside: the overlay stays a row and the list scrolls down
    await expect(insideOverlay).toBeVisible()
    await expect
      .poll(() => scrollContainer.evaluate((e) => e.scrollTop))
      .toBeGreaterThan(0)

    // the overlay stays inside the table
    const overlayBox = (await insideOverlay.boundingBox())!
    const tableBox = (await scrollContainer.boundingBox())!
    expect(overlayBox.y + overlayBox.height).toBeLessThanOrEqual(
      tableBox.y + tableBox.height + 1,
    )

    // the page itself did not scroll, the table is still where it was
    expect(
      await page.evaluate(() => document.documentElement.scrollTop),
    ).toEqual(0)
    expect(tableBox.y).toBeCloseTo(containerBox.y, 0)

    await page.mouse.up()
  })

  test("Confirm the drag overlay stays under the pointer after auto scrolling", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const scrollContainer = page.locator("[data-table-scroll-container]")
    const insideOverlay = page.getByTestId(
      "config-item-drag-overlay-inside-table",
    )
    const outsideOverlay = page.getByTestId(
      "config-item-drag-overlay-outside-table",
    )
    const containerBox = (await scrollContainer.boundingBox())!
    const headerBox = (await page.getByRole("rowgroup").nth(0).boundingBox())!
    const handleBox = (await page
      .getByRole("row")
      .nth(2)
      .getByRole("button")
      .first()
      .boundingBox())!
    const x = handleBox.x + 5
    const insideY = containerBox.y + containerBox.height / 2

    // Act
    await test.step("Scroll the list by dragging below the table", async () => {
      await page.mouse.move(x, handleBox.y + 5)
      await page.mouse.down()
      await page.mouse.move(x, handleBox.y + 20, { steps: 3 })
      await page.mouse.move(x, page.viewportSize()!.height + 60, { steps: 8 })
      await expect
        .poll(() => scrollContainer.evaluate((e) => e.scrollTop))
        .toBeGreaterThan(0)
    })

    await test.step("Leave above the table and come back in", async () => {
      await page.mouse.move(x, headerBox.y - 25, { steps: 10 })
      await expect(outsideOverlay).toBeVisible()
      await page.mouse.move(x, insideY, { steps: 6 })
      await expect(insideOverlay).toBeVisible()
    })

    // Assert
    // the middle of the overlay is on the pointer
    await expect
      .poll(async () => {
        const box = (await insideOverlay.boundingBox())!
        return Math.abs(box.y + box.height / 2 - insideY)
      })
      .toBeLessThan(5)

    await page.mouse.up()
  })
})

test("Confirm dark mode is working", async ({ configListPage, page }) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()
  await expect(page.locator("html")).toHaveAttribute("class", "light")
  await page.getByRole("button", { name: "Toggle dark mode" }).click()
  await expect(page.locator("html")).toHaveAttribute("class", "dark")
  await page.getByRole("button", { name: "Toggle light mode" }).click()
  await expect(page.locator("html")).toHaveAttribute("class", "light")
})

test("Discarding project changes reloads the current project", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const mobiFlightPage = configListPage.mobiFlightPage

  await mobiFlightPage.trackCommand("CommandMainMenu")

  await mobiFlightPage.updateProjectState({
    HasChanged: true,
    SaveStatus: "idle",
  })

  await mobiFlightPage.clearTrackedCommands()

  const projectPanel = page.getByTestId("project-panel")
  const backButton = projectPanel.locator('svg[role="button"]').first()

  await backButton.click()

  const confirmDialog = page.getByRole("dialog", {
    name: "Discard changes?",
  })

  await expect(confirmDialog).toBeVisible()

  await confirmDialog
    .getByRole("button", {
      name: "Discard changes",
    })
    .click()

  await expect(confirmDialog).not.toBeVisible()
  await expect(page).toHaveURL(/.*\/home((\/|\?).*)?/)

  const postedCommands = await mobiFlightPage.getTrackedCommands()

  expect(postedCommands).toHaveLength(1)

  const lastCommand = postedCommands!.pop()

  expect(lastCommand.key).toEqual("CommandMainMenu")
  expect(lastCommand.payload.action).toEqual("file.recent")

  const originalProject = await mobiFlightPage.getTestProjectData()

  expect(lastCommand.payload.options.project.FilePath).toEqual(
    originalProject.FilePath,
  )
})

test.describe("Filter toolbar tests", () => {
  test("Confirm `Search text` filter toolbar is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const searchTextBox = page.getByRole("textbox", { name: "Filter items" })
    const rows = page.locator("tbody tr")
    await expect(rows).toHaveCount(16)

    await searchTextBox.fill("A")
    await expect(rows).toHaveCount(4)

    await searchTextBox.fill("Ana")
    await expect(rows).toHaveCount(1)

    await searchTextBox.fill("Anaz")
    await expect(rows).toHaveCount(0)

    const clearButton = page.getByRole("button", { name: "Reset filters" })
    await expect(clearButton).not.toHaveCount(0)

    await clearButton.first().click()
    await expect(rows).toHaveCount(16)

    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")
    await rows.first().click()
    await searchTextBox.press("Backspace")
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    await expect(postedCommands).toHaveLength(0)
  })

  test("Confirm `Config Type` filter toolbar is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const configTypeFilterButton = page.getByRole("button", {
      name: "Config Type",
    })
    const outputOption = page
      .getByRole("option", { name: "Output" })
      .locator("div")
    const inputOption = page
      .getByRole("option", { name: "Input" })
      .locator("div")
    const visibleRows = page.locator("tbody tr")
    const clearFiltersOption = page.getByRole("option", {
      name: "Clear filters",
    })

    await configTypeFilterButton.click()
    await outputOption.click()
    await expect(visibleRows).toHaveCount(8)

    await inputOption.click()
    await outputOption.click()
    await expect(visibleRows).toHaveCount(8)

    await clearFiltersOption.click()
    await expect(visibleRows).toHaveCount(16)

    const inputField = page.getByPlaceholder("Config Type")
    await inputField.click()
    await inputField.fill("In")
    await inputField.press("Enter")
    await expect(visibleRows).toHaveCount(8)
    await page.locator("#root").click()
    await page.waitForTimeout(500)

    await configTypeFilterButton.click()
    await clearFiltersOption.click()
    await inputField.click()
    await inputField.fill("Out")
    await inputField.press("Enter")
    await expect(visibleRows).toHaveCount(8)
  })

  test("Confirm `Controller` filter toolbar is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const rows = page.locator("tbody tr")
    const clearFilterOption = page.getByRole("option", {
      name: "Clear filters",
    })

    await page.getByRole("button", { name: "Controller" }).click()
    await page
      .getByRole("option", { name: "WINWING Orion Joystick Base 2" })
      .locator("div")
      .click()
    await expect(rows).toHaveCount(1)
    await clearFilterOption.click()
    await expect(rows).toHaveCount(16)

    await page
      .getByRole("option", { name: "ProtoBoard" })
      .locator("div")
      .click()
    await expect(rows).toHaveCount(8)
    await clearFilterOption.click()

    await page
      .getByRole("option", { name: "not set" })
      .locator("div")
      .first()
      .click()
    await expect(rows).toHaveCount(2)
    await clearFilterOption.click()

    await page.getByPlaceholder("Controller").click()
    await page.getByPlaceholder("Controller").fill("Proto")
    await page.getByPlaceholder("Controller").press("Enter")
    await expect(rows).toHaveCount(8)
  })

  test("Confirm `Devices` filter toolbar is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const rows = page.locator("tbody tr")
    const clearFilterOption = page.getByRole("option", {
      name: "Clear filters",
    })

    await page.getByRole("button", { name: "Devices" }).click()

    // Inline function to test device type filters
    const testDeviceTypeFilter = async (
      deviceType: string,
      expectedCount: number,
    ) => {
      await page.getByRole("option", { name: deviceType }).first().click()
      await expect(rows).toHaveCount(expectedCount)
      await clearFilterOption.click()
      await expect(rows).toHaveCount(16)
    }

    const deviceTypes = [
      ["Analog Input", 2],
      ["Encoder", 2],
      ["Button", 4],
      ["Output", 1],
      ["Output Shift Register", 1],
      ["LCD Display", 1],
      ["Servo", 1],
      ["Stepper", 1],
      ["7-Segment", 1],
      ["not set", 2],
    ] as Array<[string, number]>

    for (const [deviceTypeName, expectedCount] of deviceTypes) {
      await testDeviceTypeFilter(deviceTypeName, expectedCount)
    }
  })

  test("Confirm `Names` filter toolbar is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const rows = page.locator("tbody tr")
    const clearFilterOption = page.getByRole("option", {
      name: "Clear filters",
    })

    await page.getByRole("button", { name: "Names" }).click()

    // Inline function to test device type filters
    const testDeviceNameFilter = async (
      deviceType: string,
      expectedCount: number,
    ) => {
      await page.getByRole("option", { name: deviceType }).first().click()
      await expect(rows).toHaveCount(expectedCount)
      await clearFilterOption.click()
      await expect(rows).toHaveCount(16)
    }

    const deviceNames = [
      ["POT 1", 1],
      ["Button 4", 1],
      ["ShiftRegister 1", 1],
      ["LED 2", 1],
      ["LCD 1", 1],
      ["Servo 1", 1],
      ["Stepper 1", 1],
      ["7-Segment", 1],
      ["not set", 2],
    ] as Array<[string, number]>

    for (const [deviceName, expectedCount] of deviceNames) {
      await testDeviceNameFilter(deviceName, expectedCount)
    }
  })

  test("Confirm `Names` filter toolbar uses controller device labels", async ({
    configListPage,
    page,
  }) => {
    // Arrange
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()
    await configListPage.mobiFlightPage.initWithTestData()
    const rows = page.locator("tbody tr")
    const clearFilterOption = page.getByRole("option", {
      name: "Clear filters",
    })

    // Raw names "Button 1" (joystick), "Button 21" (joystick) and "CC 1_0" (midi)
    // are offered with the labels from the controller definitions.
    const deviceLabels = [
      ["Line-Select-Key 1L", "MCDU - L1"],
      ["Mode - ALT", "AP Knob - ALT"],
      ["Button 1", "COM2 MIC"],
    ] as Array<[string, string]>

    // Act
    await page.getByRole("button", { name: "Names" }).click()

    // Assert
    for (const [deviceLabel, configName] of deviceLabels) {
      await page.getByRole("option", { name: deviceLabel, exact: true }).click()
      await expect(rows).toHaveCount(1)
      await expect(rows.first()).toContainText(configName)
      await clearFilterOption.click()
      await expect(rows).toHaveCount(16)
    }

    await expect(
      page.getByRole("option", { name: "Button 21", exact: true }),
    ).toHaveCount(0)
    await expect(
      page.getByRole("option", { name: "CC 1_0", exact: true }),
    ).toHaveCount(0)
  })

  test("Confirm filter toolbar reset is working on Project change", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const searchTextBox = page.getByRole("textbox", { name: "Filter items" })
    await searchTextBox.fill("Test")
    await expect(searchTextBox).toHaveValue("Test")

    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps(
      { Name: "Specific Project" },
    )

    await expect(searchTextBox).toHaveValue("")
  })

  test("Confirm notification is displayed when new items are added while filter is active", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    const searchTextBox = page.getByRole("textbox", { name: "Filter items" })
    await searchTextBox.fill("foobar")
    const clearButton = page
      .getByTestId("filter-toolbar")
      .getByRole("button", { name: "Reset filters" })
    await expect(clearButton).toHaveCount(1)

    const addOutputConfigButton = page.getByRole("button", {
      name: "Add Output Config",
    })
    await addOutputConfigButton.click()

    // simulate a newly created item
    await configListPage.addNewConfigItem("OutputConfigItem")

    const dialog = page.getByTestId("configwizard-dialog")
    await expect(dialog).toBeVisible()
    const notification = page.getByRole("alert")
    await expect(notification).not.toBeVisible()

    await page
      .getByTestId("dialog-config-name")
      .getByRole("textbox")
      .press("Enter")
    await page.keyboard.press("Escape")
    await expect(dialog).not.toBeVisible()
    await expect(
      notification.getByText("New config created but not visible."),
    ).toBeVisible()

    await notification.getByRole("button").click()
    await expect(searchTextBox).toHaveValue("")
    await expect(clearButton).toHaveCount(0)
  })
})

test.describe("Controller device labels are displayed correctly", () => {
  test("Confirm Joystick device labels are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()
    await configListPage.mobiFlightPage.initWithTestData()
    await expect(
      page.getByRole("cell", { name: "Line-Select-Key 1L" }),
    ).toBeVisible()
  })

  test("Confirm Midi controller device labels are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()
    await configListPage.mobiFlightPage.initWithTestData()

    const midiButtonRow = page
      .getByRole("row")
      .filter({ hasText: "Intech Studio: AC" })
      .first()
    await expect(
      midiButtonRow.getByRole("cell", { name: "Button 1" }),
    ).toBeVisible()

    const midiKnobRow = page
      .getByRole("row")
      .filter({ hasText: "Intech Studio: AC" })
      .nth(1)
    await expect(
      midiKnobRow.getByRole("cell", { name: "Knob 1" }),
    ).toBeVisible()

    const midiSliderRow = page
      .getByRole("row")
      .filter({ hasText: "Intech Studio: AC" })
      .nth(2)
    await expect(
      midiSliderRow.getByRole("cell", { name: "Slider 1" }),
    ).toBeVisible()
  })

  test("Confirm Input Action device labels are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()
    await configListPage.mobiFlightPage.initWithTestData()
    await expect(
      page
        // it has to be a row whose controller is "not set"
        .getByRole("row", { name: "not set" })

        // and it has to be the "Input Action" cell within that "not set" row
        .getByRole("cell", { name: "Input Action", exact: true }),
    ).toBeVisible()
  })

  test("Confirm Input Action device labels are displayed correctly - 2nd test", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()

    const configName = "Output config with Input Action has correct labels"
    const specificProjectProps = {
      ConfigFiles: [
        {
          ConfigItems: [
            {
              Active: true,
              GUID: "71278826-2bab-4ed6-9745-96e737c3669a",
              Name: configName,
              Type: "OutputConfigItem",
              ButtonInputConfig: {
                onPress: {
                  Type: "RetriggerInputAction",
                } as RetriggerInputAction,
              },
            } as Partial<OutputConfigItem>,
          ],
        } as Partial<ConfigFile>,
      ],
    } as Partial<Project>
    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps(
      specificProjectProps,
    )

    const row = page.getByRole("row", { name: configName })
    await expect(row).toBeVisible()

    const inputActionLabel = row.getByTestId("device-name")
    await expect(inputActionLabel).toBeVisible()
    await expect(inputActionLabel).toHaveText("Input Action")
  })

  test("Confirm Input configs without any device are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()

    const configName = "Input config without any device correct labels"
    const specificProjectProps = {
      ConfigFiles: [
        {
          ConfigItems: [
            {
              Active: true,
              Controller: {
                Name: "MobiFlight Mega",
                Serial: "SN-3F1-FDD",
              },
              GUID: "71278826-2bab-4ed6-9745-96e737c3669a",
              Name: configName,
              Type: "InputConfigItem",
            } as Partial<IConfigItem>,
          ],
        } as Partial<ConfigFile>,
      ],
    } as Partial<Project>
    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps(
      specificProjectProps,
    )

    const row = page.getByRole("row", { name: configName })
    await expect(row).toBeVisible()

    const inputActionLabel = row.getByTestId("device-name")
    await expect(inputActionLabel).not.toBeVisible()
    await expect(row).toHaveText(/not set/)
  })

  test("Confirm Output Shift Register with multiple pins are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()

    const configName = "Output Shift Register with multiple pins"
    const specificProjectProps = {
      ConfigFiles: [
        {
          ConfigItems: [
            {
              Active: true,
              Controller: {
                Name: "MobiFlight Mega",
                Serial: "SN-3F1-FDD",
              },
              Device: {
                Address: "TestShifter",
                Brightness: 255,
                Name: "TestShifter",
                PWM: false,
                Pin: "Output 0|Output 1|Output 2|Output 3|Output 4|Output 5|Output 6",
                Type: "ShiftRegister",
              },
              GUID: "71278826-2bab-4ed6-9745-96e737c3669a",
              Name: configName,
              Type: "OutputConfigItem",
            } as Partial<IConfigItem>,
          ],
        } as Partial<ConfigFile>,
      ],
    } as Partial<Project>
    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps(
      specificProjectProps,
    )

    const row = page.getByRole("row", { name: configName })
    await expect(row).toBeVisible()

    const deviceNameLabel = row.getByTestId("device-name")
    const deviceSubIndices = row.getByTestId("device-sub-index")
    await expect(deviceNameLabel).toBeVisible()
    await expect(deviceNameLabel).toHaveText("TestShifter")

    await expect(deviceSubIndices).toBeVisible()
    await expect(deviceSubIndices).toHaveText("0, 1, 2, 3, 4, 5, 6")
  })

  test("Confirm Output with multiple devices are displayed correctly", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.initControllerDefinitions()

    const configName = "Output Config with multiple Output Devices"
    const specificProjectProps = {
      ConfigFiles: [
        {
          ConfigItems: [
            {
              Active: true,
              Controller: {
                Name: "MobiFlight Mega",
                Serial: "SN-3F1-FDD",
              },
              Device: {
                Brightness: 255,
                Name: "LED 1|Backlight |Output 2",
                Pin: "LED 1|Backlight |Output 2",
                PwmMode: false,
                Type: "Output",
              },
              GUID: "71278826-2bab-4ed6-9745-96e737c3669a",
              Name: configName,
              Type: "OutputConfigItem",
            } as Partial<IConfigItem>,
          ],
        } as Partial<ConfigFile>,
      ],
    } as Partial<Project>
    await configListPage.mobiFlightPage.initWithTestDataAndSpecificProjectProps(
      specificProjectProps,
    )

    const row = page.getByRole("row", { name: configName })
    await expect(row).toBeVisible()

    const deviceNameLabel = row.getByTestId("device-name")
    const deviceSubIndices = row.getByTestId("device-sub-index")
    await expect(deviceNameLabel).toBeVisible()
    await expect(deviceNameLabel).toHaveText("LED 1")

    await expect(deviceSubIndices).toBeVisible()
    await expect(deviceSubIndices).toHaveText("Backlight , Output 2")
  })
})

test("Confirm controller link opens the controller details", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const firstRow = page.getByRole("row").nth(1)
  const controllerSettingsButton = firstRow.getByRole("link").first()

  await expect(controllerSettingsButton).toHaveCSS("opacity", "0")
  await firstRow.hover()

  await expect(controllerSettingsButton).toHaveCSS("opacity", "0.25")

  await controllerSettingsButton.hover()
  await expect(controllerSettingsButton).toHaveCSS("opacity", "1")
  await controllerSettingsButton.click()

  await expect(page).toHaveURL(/\/controllers\/SN-5FC-1CF$/)
  await expect(
    page.getByRole("heading", { name: "ProtoBoard-v2" }),
  ).toBeVisible()
})

test("Confirm Raw and Final Value update correctly", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  const rawValue = page.getByRole("row").nth(1).getByTestId("raw-value")
  const finalValue = page.getByRole("row").nth(1).getByTestId("final-value")

  await configListPage.updateConfigItemRawAndFinalValue(0, "1234", "5678")
  await expect(rawValue).toHaveText("1234")
  await expect(finalValue).toHaveText("5678")

  await configListPage.updateConfigItemRawAndFinalValue(0, "4321", "8765")
  await expect(rawValue).toHaveText("4321")
  await expect(finalValue).toHaveText("8765")
})

test("Confirm Raw Value of input configs shows the event or the value", async ({
  configListPage,
  page,
}) => {
  await configListPage.gotoPage()
  await configListPage.mobiFlightPage.initWithTestData()

  // rows start after the header row; test data items 7-9 are a button, an encoder and an analog input
  const rawValueOf = (itemIndex: number) =>
    page
      .getByRole("row")
      .nth(itemIndex + 1)
      .getByTestId("raw-value")

  await test.step("Show the event of a button as a label", async () => {
    await configListPage.updateConfigItemRawAndFinalValue(7, "PRESS", "0")
    await expect(rawValueOf(7)).toHaveText("Press")

    await rawValueOf(7).getByText("Press").hover()
    await expect(
      configListPage.mobiFlightPage.getTooltipByText("Press"),
    ).toBeVisible()
  })

  await test.step("Show the event of an encoder as a label", async () => {
    await configListPage.updateConfigItemRawAndFinalValue(8, "LEFT_FAST", "1")
    await expect(rawValueOf(8)).toHaveText("Left fast")
  })

  await test.step("Show only the value of an analog input", async () => {
    await configListPage.updateConfigItemRawAndFinalValue(9, "512", "512")
    await expect(rawValueOf(9)).toHaveText("512")
  })
})

test.describe("Responsiveness: Full Screen", () => {
  test.use({ viewport: { width: 1920, height: 1080 } })
  test("Confirm `Columns are visible` in full screen", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const columnHeaders = [
      { name: "Active", visible: true },
      { name: "Name", visible: true },
      { name: "Controller", visible: true },
      { name: "Device", visible: true },
      { name: "Status", visible: true },
      { name: "Raw Value", visible: true },
      { name: "Final Value", visible: true },
      { name: "Actions", visible: true },
    ]

    for (const header of columnHeaders) {
      const column = page
        .getByRole("columnheader", { name: header.name })
        .first()

      if (!header.visible) {
        await expect(column).not.toBeVisible()
        continue
      }
      await expect(column).toBeVisible()
    }
  })
})

test.describe("Responsiveness: Medium Screen", () => {
  test.use({ viewport: { width: 800, height: 600 } })
  test("Confirm `Columns are visible` in full screen", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const columnHeaders = [
      { name: "Active", visible: true },
      { name: "Name", visible: true },
      { name: "Controller", visible: false },
      { name: "Device", visible: true },
      { name: "Status", visible: true },
      { name: "Raw Value", visible: true },
      { name: "Final Value", visible: true },
      { name: "Actions", visible: true },
    ]

    for (const header of columnHeaders) {
      const column = page
        .getByRole("columnheader", { name: header.name })
        .first()

      if (!header.visible) {
        await expect(column).not.toBeVisible()
        continue
      }
      await expect(column).toBeVisible()
    }
  })
})

test.describe("Responsiveness: Small Screen", () => {
  test.use({ viewport: { width: 784, height: 600 } })
  test("Confirm `Columns are visible` in full screen", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()

    const columnHeaders = [
      { name: "Active", visible: true },
      { name: "Name", visible: true },
      { name: "Controller", visible: false },
      { name: "Device", visible: true },
      { name: "Status", visible: true },
      { name: "Raw Value", visible: true },
      { name: "Final Value", visible: true },
      { name: "Actions", visible: true },
    ]

    for (const header of columnHeaders) {
      const column = page
        .getByRole("columnheader", { name: header.name })
        .first()

      if (!header.visible) {
        await expect(column).not.toBeVisible()
        continue
      }
      await expect(column).toBeVisible()
    }
  })
})

test.describe("Selection: Select / Deselect actions", () => {
  test.use({ viewport: { width: 1024, height: 800 } })
  test("Confirm `selection` of single item is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    // We have to use the name cell key to click on the row for selection
    // Simply using the row would click the link to open controller management view
    const firstRowNameCell = configListPage.getClickableConfigListRowCell(1)
    const selectionButton = page.getByRole("button", { name: "rows selected" })

    await firstRowNameCell.click()
    await expect(selectionButton).toHaveText("1 rows selected")
  })

  test("Confirm `selection` of multiple items is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRowNameCell = configListPage.getClickableConfigListRowCell(1)
    const fourthRowNameCell = configListPage.getClickableConfigListRowCell(4)
    const selectionButton = page.getByRole("button", { name: "rows selected" })

    await firstRowNameCell.click()
    await expect(selectionButton).toHaveText("1 rows selected")
    await page.keyboard.down("Shift")
    await fourthRowNameCell.click()
    await page.keyboard.up("Shift")
    await expect(selectionButton).toHaveText("4 rows selected")
  })

  test("Confirm `selection` context menu is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRowNameCell = configListPage.getClickableConfigListRowCell(1)
    const fourthRowNameCell = configListPage.getClickableConfigListRowCell(4)
    const selectionButton = page.getByRole("button", { name: "rows selected" })
    const selectionDeleteButton = page.getByRole("option", {
      name: "Delete selected",
    })
    const selectionToggleButton = page.getByRole("option", {
      name: "Toggle selected",
    })
    const selectionClearButton = page.getByRole("option", {
      name: "Clear selection",
    })

    await firstRowNameCell.click()
    await page.keyboard.down("Shift")
    await fourthRowNameCell.click()
    await page.keyboard.up("Shift")
    await selectionButton.click()

    await expect(selectionDeleteButton).toBeVisible()
    await expect(selectionToggleButton).toBeVisible()
    await expect(selectionClearButton).toBeVisible()
  })

  test("Confirm `delete` of multiple items is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRowNameCell = configListPage.getClickableConfigListRowCell(1)
    const fourthRowNameCell = configListPage.getClickableConfigListRowCell(4)
    const selectionButton = page.getByRole("button", { name: "rows selected" })
    const selectionDeleteButton = page.getByRole("option", {
      name: "Delete selected",
    })

    await firstRowNameCell.click()
    await page.keyboard.down("Shift")
    await fourthRowNameCell.click()
    await page.keyboard.up("Shift")
    await selectionButton.click()

    await selectionDeleteButton.click()
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandConfigBulkAction")
    expect(lastCommand.payload.action).toEqual("delete")

    await expect(selectionButton).not.toBeVisible()
  })

  test("Confirm `toggle` of multiple items is working", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRowNameCell = configListPage.getClickableConfigListRowCell(1)
    const fourthRowNameCell = configListPage.getClickableConfigListRowCell(4)
    const selectionButton = page.getByRole("button", { name: "rows selected" })
    const selectionToggleButton = page.getByRole("option", {
      name: "Toggle selected",
    })

    await firstRowNameCell.click()
    await page.keyboard.down("Shift")
    await fourthRowNameCell.click()
    await page.keyboard.up("Shift")
    await selectionButton.click()

    await selectionToggleButton.click()
    const postedCommands =
      await configListPage.mobiFlightPage.getTrackedCommands()
    const lastCommand = postedCommands!.pop()
    expect(lastCommand.key).toEqual("CommandConfigBulkAction")
    expect(lastCommand.payload.action).toEqual("toggle")
  })

  test.describe("Context menu on a selection of rows", () => {
    test.use({ viewport: { width: 1024, height: 800 } })

    test.beforeEach(async ({ configListPage, page }) => {
      await configListPage.gotoPage()
      await configListPage.mobiFlightPage.initWithTestData()
      await configListPage.mobiFlightPage.trackCommand(
        "CommandConfigBulkAction",
      )

      await configListPage.getClickableConfigListRowCell(1).click()
      await page.keyboard.down("Shift")
      await configListPage.getClickableConfigListRowCell(4).click()
      await page.keyboard.up("Shift")
    })

    test("Confirm right click on a selected row keeps the selection", async ({
      page,
    }) => {
      const selectionMenu = page.getByTestId(
        "config-item-selection-context-menu",
      )

      await page.getByRole("row").nth(2).click({ button: "right" })

      await expect(selectionMenu).toContainText("4 rows selected")
      await expect(selectionMenu.getByRole("menuitem")).toHaveText([
        "Delete selected",
        "Toggle selected",
        "Clear selection",
      ])
      // the open menu hides the rest of the page from the accessibility tree
      await expect(
        page.getByRole("button", {
          name: "rows selected",
          includeHidden: true,
        }),
      ).toHaveText("4 rows selected")
    })

    test("Confirm right click on another row selects only that row", async ({
      page,
    }) => {
      await page.getByRole("row").nth(5).click({ button: "right" })

      await expect(page.getByTestId("config-item-context-menu")).toBeVisible()
      await expect(
        page.getByTestId("config-item-selection-context-menu"),
      ).not.toBeVisible()
      // the open menu hides the rest of the page from the accessibility tree
      await expect(
        page.getByRole("button", {
          name: "rows selected",
          includeHidden: true,
        }),
      ).toHaveText("1 rows selected")
    })

    test("Confirm `delete` applies to all selected rows", async ({
      configListPage,
      page,
    }) => {
      await page.getByRole("row").nth(2).click({ button: "right" })
      await page.getByRole("menuitem", { name: "Delete selected" }).click()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      expect(postedCommands).toHaveLength(1)
      expect(postedCommands![0].payload.action).toEqual("delete")
      expect(postedCommands![0].payload.items).toHaveLength(4)
      await expect(
        page.getByRole("button", { name: "rows selected" }),
      ).not.toBeVisible()
    })

    test("Confirm `toggle` applies to all selected rows and keeps the selection", async ({
      configListPage,
      page,
    }) => {
      await page.getByRole("row").nth(2).click({ button: "right" })
      await page.getByRole("menuitem", { name: "Toggle selected" }).click()

      const postedCommands =
        await configListPage.mobiFlightPage.getTrackedCommands()
      expect(postedCommands).toHaveLength(1)
      expect(postedCommands![0].payload.action).toEqual("toggle")
      expect(postedCommands![0].payload.items).toHaveLength(4)
      await expect(
        page.getByRole("button", { name: "rows selected" }),
      ).toHaveText("4 rows selected")
    })

    test("Confirm `clear` removes the selection", async ({ page }) => {
      await page.getByRole("row").nth(2).click({ button: "right" })
      await page.getByRole("menuitem", { name: "Clear selection" }).click()

      await expect(
        page.getByRole("button", { name: "rows selected" }),
      ).not.toBeVisible()
    })

    test("Confirm menu keys do not trigger the table shortcuts", async ({
      configListPage,
      page,
    }) => {
      const selectionMenu = page.getByTestId(
        "config-item-selection-context-menu",
      )

      await test.step("Escape closes the menu and keeps the selection", async () => {
        await page.getByRole("row").nth(2).click({ button: "right" })
        await expect(selectionMenu).toBeVisible()
        await page.keyboard.press("Escape")
        await expect(selectionMenu).not.toBeVisible()
        await expect(
          page.getByRole("button", { name: "rows selected" }),
        ).toHaveText("4 rows selected")
      })

      await test.step("Delete does not delete the selection", async () => {
        await page.getByRole("row").nth(2).click({ button: "right" })
        await expect(selectionMenu).toBeFocused()
        await page.keyboard.press("Delete")
        await expect(selectionMenu).toBeVisible()

        const postedCommands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        expect(postedCommands).toHaveLength(0)
      })

      await test.step("Space runs only the focused menu item", async () => {
        await page.keyboard.press("ArrowDown")
        await page.keyboard.press("ArrowDown")
        await expect(
          selectionMenu.getByRole("menuitem", { name: "Toggle selected" }),
        ).toBeFocused()
        await page.keyboard.press("Space")
        await expect(selectionMenu).not.toBeVisible()

        const postedCommands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        expect(postedCommands).toHaveLength(1)
        expect(postedCommands![0].payload.action).toEqual("toggle")
      })
    })
  })
})

test.describe("Confirm context menu actions are working", () => {
  test.use({ viewport: { width: 1024, height: 800 } })
  test("Confirm context menu shows on right click", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRow = page.getByRole("row").nth(1)

    const menuOptions = [
      { label: "Edit", key: null },
      { label: "Rename", key: null },
      { label: "Delete", key: "CommandConfigBulkAction" },
      { label: "Duplicate", key: "CommandConfigContextMenu" },
      { label: "Test", key: "CommandConfigContextMenu" },
    ]

    configListPage.mobiFlightPage.trackCommand(`CommandConfigContextMenu`)

    for (const { label, key } of menuOptions) {
      await firstRow.click({ button: "right" })
      const contextMenu = page.getByTestId("config-item-context-menu")
      await expect(contextMenu).toBeVisible()

      if (label === "Rename") {
        const inlineEdit = firstRow.getByRole("textbox")
        await expect(inlineEdit).not.toBeVisible()
      }

      const menuItem = contextMenu.getByRole("menuitem", { name: label })
      await expect(menuItem).toBeVisible()

      await menuItem.click()

      if (key) {
        const postedCommands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        const matchingCommands = postedCommands?.filter(
          (command) =>
            command.key === key &&
            command.payload.action === label.toLowerCase(),
        )

        expect(matchingCommands).toHaveLength(1)

        if (key === "CommandConfigBulkAction") {
          expect(matchingCommands![0].payload.items).toHaveLength(1)
        }
      }

      if (label === "Edit") {
        const dialog = page.getByTestId("configwizard-dialog")
        await expect(dialog).toBeVisible()
        await page.keyboard.press("Escape")
        await expect(dialog).not.toBeVisible()
      }

      if (label === "Rename") {
        const inlineEdit = firstRow.getByRole("textbox")
        await expect(inlineEdit).toBeVisible()
      }
    }
  })

  test("Confirm context menu shows on button click", async ({
    configListPage,
    page,
  }) => {
    await configListPage.gotoPage()
    await configListPage.mobiFlightPage.initWithTestData()
    await configListPage.mobiFlightPage.trackCommand("CommandConfigBulkAction")

    const firstRow = page.getByRole("row").nth(1)
    const contextMenuButton = firstRow
      .getByRole("button", { name: "Open menu" })
      .first()

    const menuOptions = [
      { label: "Edit", key: null },
      { label: "Rename", key: null },
      { label: "Delete", key: "CommandConfigBulkAction" },
      { label: "Duplicate", key: "CommandConfigContextMenu" },
      { label: "Test", key: "CommandConfigContextMenu" },
    ]

    configListPage.mobiFlightPage.trackCommand(`CommandConfigContextMenu`)

    for (const { label, key } of menuOptions) {
      await contextMenuButton.click()
      const contextMenu = page.getByTestId("config-item-context-menu")
      await expect(contextMenu).toBeVisible()

      if (label === "Rename") {
        const inlineEdit = firstRow.getByRole("textbox")
        await expect(inlineEdit).not.toBeVisible()
      }

      const menuItem = contextMenu.getByRole("menuitem", { name: label })
      await expect(menuItem).toBeVisible()

      await menuItem.click()

      if (key) {
        const postedCommands =
          await configListPage.mobiFlightPage.getTrackedCommands()
        const matchingCommands = postedCommands?.filter(
          (command) =>
            command.key === key &&
            command.payload.action === label.toLowerCase(),
        )

        expect(matchingCommands).toHaveLength(1)

        if (key === "CommandConfigBulkAction") {
          expect(matchingCommands![0].payload.items).toHaveLength(1)
        }
      }

      if (label === "Edit") {
        const dialog = page.getByTestId("configwizard-dialog")
        await expect(dialog).toBeVisible()
        await page.keyboard.press("Escape")
        await expect(dialog).not.toBeVisible()
      }

      if (label === "Rename") {
        const inlineEdit = firstRow.getByRole("textbox")
        await expect(inlineEdit).toBeVisible()
      }
    }
  })
})
