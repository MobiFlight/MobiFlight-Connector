# Controller detection and firmware jobs

Status: **implemented** for the controller management (issue #1694 "[Redesign] Create a Controller
Management view", PR #3728 "Controller management: install, update and remove firmware").

## The rule

- **Detection runs on its own.** The serial port monitor and the drive monitor report boards coming
  and going, and `MobiFlightCache` keeps its lists up to date from those reports. Nothing pauses it,
  not even a firmware job.
- **Firmware jobs only listen.** A job never writes a board into detection's lists that a monitor
  will report. It only updates a board that keeps its port, because no monitor reports that board
  again.

Whether a board keeps its port comes from its board definition:
`FirmwareUpdateStep.PortGoesAwayWhileFlashing` is `Connection.ForceResetOnFirmwareUpdate`. A board
that is reset for flashing (Raspberry Pi Pico, Pro Micro) starts its bootloader, so its port goes
away and it comes back on a new port. A Pico in boot mode has the same board definition, so it goes
the same way. A Mega or an Uno keeps its port.

## Steps of a firmware job

The flash steps only flash. `ExecutionManager.CreateFlashSteps` and
`ExecutionManager.CreateRemoveSteps` pick the step that follows, from that one question.

| Job | Port stays (Mega, Uno) | Port changes (Pico, Pro Micro) |
|---|---|---|
| Install | `InstallFirmware` → `ReconnectController` → (`UploadDeviceConfiguration`) | `InstallFirmware` → `WaitForControllerConnect` → (`UploadDeviceConfiguration`) |
| Update | `UpdateFirmware` → `ReconnectController` | `UpdateFirmware` → `WaitForControllerConnect` |
| Remove | `RemoveFirmware` → `ClearFirmwareInfo` | `RemoveFirmware` |

- `ReconnectControllerStep` connects to the board, reads its new firmware and serial, and updates
  the detected boards (`MobiFlightCache.RefreshModule`).
- `WaitForControllerConnectStep` listens to `MobiFlightCache.ModuleConnected` from the moment the
  job is created, because the board can come back while the flash is still running. It takes the
  first board that has MobiFlight firmware of the type the job installed, and the job continues
  with that board's serial.
- `ClearFirmwareInfoStep` turns the board back into a compatible board without firmware: no
  version, no serial, the name of its board definition.

"Try again" on a failed step runs only the steps that didn't succeed. A failed reconnect or wait
doesn't flash the board again.

## Detection

```mermaid
flowchart LR
  SPM["Serial port monitor<br/>COM ports"] -->|port appears| Probe["Detection probes the port<br/>Connect + GetInfo"]
  DM["Drive monitor<br/>USB drives"] -->|drive appears| AddDrive["Detection adds the drive"]
  Probe --> Detected[("Detected boards<br/>AvailableComModules")]
  Probe -->|has MobiFlight firmware| Modules[("MobiFlight modules<br/>Modules")]
  AddDrive --> Detected
  Probe -->|ModuleConnected| Listeners["Listeners<br/>UI, firmware jobs"]
  AddDrive -->|ModuleConnected| Listeners
  SPM -->|port goes away| Remove["Detection removes it from both lists<br/>ModuleRemoved"]
  DM -->|drive goes away| Remove
```

## A board that keeps its port

No monitor reports anything while a Mega is flashed, so the job reconnects to the board itself.

```mermaid
sequenceDiagram
  participant Job as Firmware job
  participant SPM as Serial port monitor
  participant Det as Detection
  Job->>Job: InstallFirmware on COM3
  Note over SPM: COM3 stays, no event
  Job->>Job: ReconnectController on COM3, MobiFlight Mega, serial SN-456
  Job->>Det: RefreshModule for COM3
  Job->>Job: UploadDeviceConfiguration to SN-456
```

Removing the firmware ends with `ClearFirmwareInfo`: COM3 stays in the detected boards as a board
without firmware and leaves the MobiFlight modules.

## A board that changes its port

The monitors report everything, and detection handles it like a board that is unplugged and
plugged in again. The job doesn't touch detection's lists.

```mermaid
sequenceDiagram
  participant Job as Firmware job
  participant DM as Drive monitor
  participant SPM as Serial port monitor
  participant Det as Detection
  Job->>Job: InstallFirmware, copy the .uf2 to E:\
  DM->>Det: E:\ went away
  Det->>Det: Remove E:\
  SPM->>Det: COM7 appeared
  Det->>Det: Probe COM7: MobiFlight RaspiPico, serial SN-123, add it
  Det-->>Job: ModuleConnected COM7
  Job->>Job: WaitForControllerConnect: firmware type matches, continue as SN-123
  Job->>Job: UploadDeviceConfiguration to SN-123
```

A Pico on COM5 has more events in between: COM5 goes away, the boot drive appears, the drive goes
away and COM7 appears. The drive has no firmware, so the wait step ignores it.

Removing the firmware only flashes. Detection does the rest:

```mermaid
sequenceDiagram
  participant Job as Firmware job
  participant DM as Drive monitor
  participant SPM as Serial port monitor
  participant Det as Detection
  Job->>Job: RemoveFirmware, flash the reset firmware
  SPM->>Det: COM5 went away
  Det->>Det: Remove COM5 from both lists
  DM->>Det: E:\ appeared
  Det->>Det: Add E:\ to the detected boards
  Note over Job: Done. Remove doesn't wait.
```

## While a job runs

- **Auto connect pauses.** `ExecutionManager.OnFirmwareJobsRunningChanged` stops it while any job
  runs. Whether jobs still need that is open.
- **No pop-ups for the flashed boards.** `MainForm.Module_Connected` shows no "new controller" or
  "update available" notification while a job runs, because the flashed boards come and go.
- **The row keeps its place in the list.** A job renames the controller, e.g. a Mega goes from
  "Arduino Mega 2560" to "MobiFlight Mega" to its device configuration's name. The list sorts a row
  with a job by `FirmwareJob.Name`, the name when the job started, so the row moves once, when the
  job is done.

## Limits

- **Wait matches by firmware type only.** Two Picos flashed at the same time could swap. We are
  going to force jobs for boards that change their port to run one after another, so only one such
  board is flashed at a time. Until then, flash them one by one. See #1149 "Pro Micro boards cannot
  update firmware in parallel".
- **A Pico is still a rough experience.** File Explorer opens for the boot drive, and its row
  changes identity during a job. See #3730 "Controller management: smoother firmware jobs for the
  Raspberry Pi Pico".
