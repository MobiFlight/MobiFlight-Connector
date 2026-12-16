import { Controller } from "@/types/controller"
import { MobiFlightPage } from "./MobiFlightPage"
import connectedControllers from "../data/connectedControllers.testdata.json" with { type: "json" }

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

  /**
   * Publishes the test controllers plus one disabled and one disconnected controller,
   * one compatible board without MobiFlight firmware, one ignored port,
   * one port in use by another app and one port that does not respond
   */
  async initWithDisabledAndDisconnectedControllers() {
    const controllers: Partial<Controller>[] = [
      ...(connectedControllers as Partial<Controller>[]),
      {
        Name: "BU0836 Interface",
        Serial: "JS-disabled-1",
        ConnectionStatus: "Detected",
        Enabled: false,
        Devices: [],
      },
      {
        Name: "X-TOUCH MINI",
        Serial: "MI-disconnected-1",
        ConnectionStatus: "Disconnected",
        Enabled: true,
        Devices: [],
      },
      {
        Name: "Arduino Mega 2560",
        Serial: "PORT-COM3",
        Port: "COM3",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [],
      },
      {
        Name: "Arduino Pro Micro",
        Serial: "PORT-COM7",
        Port: "COM7",
        ConnectionStatus: "Detected",
        Enabled: false,
        Devices: [],
      },
      {
        Name: "Arduino Nano",
        Serial: "PORT-COM9",
        Port: "COM9",
        ConnectionStatus: "Busy",
        Enabled: true,
        Devices: [],
      },
      {
        Name: "Arduino Uno",
        Serial: "PORT-COM11",
        Port: "COM11",
        ConnectionStatus: "NotResponding",
        Enabled: true,
        Devices: [],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  /** Publishes one MobiFlight controller with an output and two output shift registers */
  async initWithOutputShiftRegisterController() {
    const controllers: Partial<Controller>[] = [
      {
        Name: "Annunciator Panel",
        Serial: "SN-ANNUNCIATOR",
        ConnectionStatus: "Detected",
        Enabled: true,
        Devices: [
          {
            Name: "Annunciators",
            Label: "Annunciators",
            Type: "ShiftRegister",
            Capabilities: { Pins: 16 },
          },
          { Name: "Gear Light", Label: "Gear Light", Type: "Output" },
          {
            Name: "Warnings",
            Label: "Warnings",
            Type: "ShiftRegister",
            Capabilities: { Pins: 8 },
          },
        ],
      },
    ]
    await this.mobiFlightPage.publishMessage({
      key: "ConnectedControllers",
      payload: { Controllers: controllers },
    })
  }

  getControllerList() {
    return this.mobiFlightPage.page.getByRole("list", { name: "Controllers" })
  }

  getControllerItems() {
    return this.getControllerList().getByRole("listitem")
  }

  async gotoDetailsPage(serial: string) {
    await this.mobiFlightPage.page.goto(
      `${this.getPageUrl()}/${encodeURIComponent(serial)}`,
      { waitUntil: "networkidle" },
    )
  }

  getDetailsSection() {
    return this.mobiFlightPage.page.getByRole("region", { name: "Details" })
  }

  getDevicesSection() {
    return this.mobiFlightPage.page.getByRole("region", { name: "Devices" })
  }

  /** The devices of one type, e.g. "Button" or "LCD Display" */
  getDeviceList(typeLabel: string) {
    return this.getDevicesSection().getByRole("list", {
      name: typeLabel,
      exact: true,
    })
  }
}
