import { MobiFlightPage } from "./MobiFlightPage"

export class ControllerManagementPage {
  constructor(public readonly mobiFlightPage: MobiFlightPage) {}

  getPageUrl() {
    return "http://localhost:5173/controllers"
  }

  async gotoPage() {
    await this.mobiFlightPage.page.goto(this.getPageUrl(), {
      waitUntil: "networkidle",
    })
  }

  getControllerList() {
    return this.mobiFlightPage.page.getByRole("list", { name: "Controllers" })
  }

  getControllerItems() {
    return this.getControllerList().getByRole("listitem")
  }
}
