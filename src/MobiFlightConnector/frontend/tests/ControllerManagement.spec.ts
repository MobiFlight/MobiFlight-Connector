import { test, expect } from "./fixtures"

test.describe("Controller Management", () => {
  test("Controller Management - Lists connected controllers sorted by name with their type", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()
    await controllerManagementPage.mobiFlightPage.initWithConnectedControllers()

    await test.step("Show headline and tagline", async () => {
      await expect(
        page.getByRole("heading", { name: "Controller Management" }),
      ).toBeVisible()
      await expect(
        page.getByText("Manage all controllers connected to MobiFlight."),
      ).toBeVisible()
    })

    await test.step("List every controller sorted by name", async () => {
      await expect(controllerManagementPage.getControllerItems()).toHaveText([
        /Alpha Flight Controls Lite/,
        /Bravo Throttle Quadrant/,
        /MFG Crosswind V2\/3/,
        /miniCOCKPIT miniFCU/,
        /Octavi/,
        /ProtoBoard-v2/,
        /Throttle B/,
      ])
    })

    await test.step("Show the controller type of each controller", async () => {
      const items = controllerManagementPage.getControllerItems()
      await expect(
        items.filter({ hasText: "Alpha Flight Controls Lite" }),
      ).toContainText("HID controller")
      await expect(items.filter({ hasText: "ProtoBoard-v2" })).toContainText(
        "MobiFlight",
      )
      await expect(items.filter({ hasText: "Throttle B" })).toContainText(
        "Arcaze",
      )
    })
  })

  test("Controller Management - Show empty state without controllers", async ({
    controllerManagementPage,
    page,
  }) => {
    await controllerManagementPage.gotoPage()

    await expect(page.getByText("No controllers connected.")).toBeVisible()
    await expect(controllerManagementPage.getControllerList()).toHaveCount(0)
  })
})
