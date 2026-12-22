# Controller management: use cases

For each use case: who does it and when, what they want to get out of it, how it works in **MobiFlight legacy** with its **pains** and **missing functions**, and how it works in the **new** controller management with the **pain relievers** and **added functions**.

- **P** = pain, **G** = gain (what the user wants to get out of it), **M** = missing function in MobiFlight legacy.
- In the new flows, "→ P1.2" means "this relieves pain P1.2".
- **MobiFlight legacy** is the WinForms settings dialog that the controller management replaces.
- The new flows say what the user does and sees. The layout is decided in the design, within the [placement rules](placement-rules.md).
- Decisions (D…) are in [decisions.md](decisions.md).

UC1–UC8 are part of the controller management. UC9–UC12 are separate topics, described here because they reuse its building blocks.

| Use case | How often | Scope |
|---|---|---|
| UC1 Set up a new MobiFlight controller | rare, once per controller | controller management |
| UC2 Ready-made controller (partner or community product) | rare | controller management |
| UC3 Build the hardware step by step | frequent while building a panel | controller management |
| UC4 Give devices meaningful names | while building and tidying up | controller management |
| UC5 Keep the firmware up to date | after MobiFlight updates | controller management |
| UC6 Troubleshooting | rare, stressful | controller management |
| UC7 Back up, share, replace a controller | rare | controller management |
| UC8 Controller settings: name, serial, remove firmware | rare | controller management |
| UC9 Guided onboarding for newcomers | once per user | separate topic |
| UC10 Discover partner products | occasionally | separate topic |
| UC11 Find bundled configs and aircraft projects | occasionally | separate topic |
| UC12 Identify which physical controller is selected | with several controllers | separate topic |

---

## UC1 Set up a new MobiFlight controller

**Who and when.** Someone plugs in a fresh microcontroller board (Arduino, Pico …). Often it's their very first contact with MobiFlight. It happens at startup or while MobiFlight is running.

**What they want.** Get the right firmware onto the board without fear of breaking something, then know what to do next.

**Gains**
- G1.1 Confidence that the right firmware goes onto the right board.
- G1.2 Not being interrupted by pop-ups while doing something else.
- G1.3 Knowing the next step after the install.
- G1.4 Partner customers are done without ever seeing a pin.

### MobiFlight legacy

1. MobiFlight detects a compatible board without MobiFlight firmware, **at startup or when it's plugged in while running**.
2. Only if the setting "Scan for compatible boards and upload latest firmware" (auto-install) is on: a **pop-up** "Upload firmware now?". **P1.1, P1.2**
   - Yes: the automatic install uses **Core boards only**. A board that could be several types is skipped with "flash manually". **P1.3**
   - No: a second pop-up offers to turn auto-install off.
3. By hand: Extras → Controller Management → classic settings → MobiFlight tab. The tree lists the board as "compatible". Right-click or toolbar → **Update firmware ▸**, then a nested menu: Core boards / Partner boards (grouped by project, with a small project icon) / Community ▸. Boards are listed **by name, without pictures of the boards**. **P1.4**
4. Unclear board: the dialog says, in text, that it "could be a Nano, Uno or Mega", and later offers a dropdown. **P1.3**
5. A **modal progress window**: "{name} ({port}) 1/1" with a fake progress bar; everything else is blocked. **P1.5**
6. A result window: success, or the list of controllers that failed.
7. Back in the tree, the board is a MobiFlight controller. Nothing says what comes next (name it, add devices, upload: UC3). **P1.6** A partner product's ready-made config hides behind "Upload default config" (UC2). **P1.7**
8. Two boards with the same USB chip (e.g. a Nano and a Mega, both CH340) both show as "compatible", and the user can't tell which is which. **P1.8**

**Pains**
- P1.1 The pop-up gets clicked through without reading. Users have flashed controllers they didn't mean to, or with the wrong firmware ("always recoverable, but not intended").
- P1.2 The prompt can appear even when the automatic check is off (#3413). There are two separate checks with two pop-ups (new board, outdated firmware).
- P1.3 Boards that share a USB ID are skipped or described in confusing text (#3509 is related: a Mega shows up as an Uno after an update).
- P1.4 A nested menu of names; partner and community products are hard to find.
- P1.5 A modal progress window blocks the app.
- P1.6 No guidance after the install.
- P1.7 The ready-made config is hidden.
- P1.8 Identical-looking boards can't be told apart.

**Missing in MobiFlight legacy**
- M1.1 Help to identify the board, e.g. by picture.
- M1.2 A way to see which physical controller is selected (→ UC12).

### New

1. **Notification**: "New controller found on COM5". Same at startup and while running. It doesn't block, and nothing is flashed yet. → P1.1, P1.2
2. "Show controller" opens the **controller details**: the **detected board type** if MobiFlight knows it, an "Install firmware" button, and the Enabled switch for a board that isn't meant for MobiFlight. → P1.6
3. "Install firmware" opens the **install drawer**. It asks everything before anything is flashed:
   - **Which board**, with pictures ("Does it look like this, or like this?") and "Not sure". Only when MobiFlight isn't sure. → P1.3, M1.1
   - **Which firmware**: MobiFlight firmware / Partner products / Community products, every option with a picture. If only one fits, it's preselected. → P1.4
   - **Which device configuration**: "Build your own" (preselected, unless the board definition turns it off) or one of the predefined configurations (UC2).
   - What gets installed ("MobiFlight 2.5.1 on the Arduino Mega 2560 at COM5") and **Install**.
4. Install closes the drawer and starts **one job** for this controller. Its steps run one after the other; a step runs only if the one before succeeded. While it runs, the controller's row shows only picture, name and type, plus a progress bar and the current step ("Step 1 of 2 · installing the firmware"); the details show the same progress. Nothing blocks; other controllers can be installed meanwhile. → P1.5
   - Failure: the row and the details name the failed step, with "Try again". Nothing is rolled back.
5. Done:
   - Still on the details: MobiFlight firmware without a configuration switches to **"Edit device configuration"** (UC3). → P1.6 With a configuration, the details stay, with the devices ready to test. → P1.7
   - Somewhere else: a notification ("Arduino Mega 2560 is set up and ready to use") leads to the same place.

Related: D38–D41, D43, D74–D76. P1.8: see UC12.

---

## UC2 Ready-made controller (partner or community product)

**Who and when.** Someone bought a partner product or built a community controller. Right after UC1.

**What they want.** Plug it in and have it work. They never want to see pins.

**Gains**
- G2.1 Install, and it's ready: no config to find or pick.
- G2.2 See that it works before building a project.
- G2.3 Find the product's website, docs and support.

### MobiFlight legacy

1. Install the firmware through Update firmware ▸ Partner boards ▸ project ▸ board (same nested menu as UC1). **P2.1**
2. Progress window, result window.
3. The info panel shows a community block: project name, picture, Website / Docs / Support buttons.
4. Find and click **"Upload default config"**. **P2.2** With several configs, a menu lists them by name and description. **P2.3**
5. It loads the `.mfmc` and uploads right away: a confirm pop-up, a progress window, "Upload finished". **P2.4**
6. Close the dialog, build configs in the project to see whether the panel works. **P2.5**

**Pains**
- P2.1 Partner products hide three menu levels deep.
- P2.2 The ready-made config is a separate button the user has to discover.
- P2.3 Several configs: the user must pick by name.
- P2.4 Open and upload are chained, with confirm, progress and result windows.
- P2.5 Checking that the product works needs a project config.

**Missing in MobiFlight legacy**
- M2.1 A quick check that the product works.
- M2.2 Seeing the aircraft projects the product ships with (→ UC11).

### New

1. **Install drawer** (UC1), Partner products or Community products: the products with their own pictures. Pick yours. → P2.1
2. One bundled configuration: no question. Several (e.g. board versions, or the captain and first officer side of a panel): the drawer asks which one, by name and description. → P2.2, P2.3
3. **Install**: one job installs the firmware, then the configuration; the configuration step runs only if the firmware step succeeded. Progress on the row and in the details; no confirm or result windows. → P2.4
   - The configuration step failed: the firmware stays installed, with "Try again".
4. **Controller details**: the devices are there. Inputs light up when used; outputs have **Test**. → P2.5, M2.1
5. **Controller settings** shows Website / Docs / Support.

Related: D43, D74, D76, D26, D27.

---

## UC3 Build the hardware step by step

**Who and when.** Panel builders. The core loop, many times per panel: wire a part, tell MobiFlight about it, check that it works, repeat.

**What they want.** Tell MobiFlight about the part they just wired, with the pins they actually used, and see it work right away.

**Gains**
- G3.1 See each part work right after wiring it, without building a project config.
- G3.2 The wiring is documented: which pin does what, with notes such as the wire color.
- G3.3 Mistakes are cheap: undo, swap pins directly, no fear of losing work.
- G3.4 Everything in one place, with fewer clicks and no pop-ups.

### MobiFlight legacy

1. Extras → Controller Management → classic settings → MobiFlight tab → select the controller in the tree. With outdated firmware, editing is blocked: "Editing is disabled due to outdated firmware."
2. Toolbar or right-click **Add device ▸**: a menu of 11 types plus Custom devices ▸. **P3.1**
   - Limits are checked **after** picking: "You cannot add another {type}. The maximum is {n} on a {board}.", not enough free pins, no I2C pins: error pop-ups. **P3.2**
3. The new device gets the **first free pins** and a generated name. **P3.3** It's selected and its form opens.
4. **Pin dropdowns list only free pins** plus the current one. Swapping two pins needs a detour through a free pin. **P3.4** Nothing shows which pin is used by what. **P3.5**
   - An LCD silently takes all I2C pins. An I2C custom device probably stores its address as a pin number (0x27 → pin 39 on a Mega), so the real I2C pins stay "free" (#1459). **P3.6**
5. Per-type settings (encoder type, stepper preset, display size …). Quirks: stepper speed and acceleration are shown but never stored **P3.7**; the multiplexer's select pins can only be edited on the first multiplexer **P3.8**.
6. **Name**: every invalid character or a too-long name opens a pop-up, the name gets cut, a duplicate is renamed automatically with a hint. **P3.9**
7. "Changed" shows only as an icon on the controller. **P3.10** There's no undo. **P3.11**
8. **Upload config** (toolbar): confirm pop-up "Update your module with the current configuration?" → size check "Your config is too long, make some labels shorter" (which ones?) → progress window (upload, reset, reload, update name) → "Upload finished" or "finished with error". **P3.12**
   - Beginners miss the upload button (#760). An empty configuration can't be uploaded (#1224).
9. OK or Cancel with changes not uploaded: "You will lose these changes. Continue?" Cancel keeps the changes anyway (#3161). **P3.13**
10. To check the part: close the dialog, create a config in the project, run it, look at the hardware. If it's wrong, back to step 1. **P3.14**

**Pains**
- P3.1 A nested menu (#1158).
- P3.2 A type that can't be added fails only after clicking.
- P3.3 Guessed pins rarely match the real wiring.
- P3.4 Only free pins offered; swapping is a dance (#573).
- P3.5 No way to see which pin is used by what.
- P3.6 I2C pins aren't reserved correctly (#1459). Plus about ten pin-rule bugs: Nano A6/A7 offered for digital use (#1766), Pro Micro pins 0/1 for a shift register (#1665), TM1637 with only 2 free pins (#2340), RP2040 pin 0 as auto-zero (#1881), stepper pin labels for drivers (#1757, #1765), auto-zero reverse logic (#1320, #1882), custom device without pins (#1461), custom device type not stored (#1667), switching between two TM1637 (#3190), crash when changing 7-segment settings while values show (#2557).
- P3.7 Stepper speed and acceleration can't be set.
- P3.8 Multiplexer select pins editable on the first multiplexer only; the implementation is poor overall (#1193).
- P3.9 Name pop-ups on every keystroke, silent cutting and renaming (#342).
- P3.10 No overview of what changed.
- P3.11 No undo.
- P3.12 Three windows per upload; an unclear size error.
- P3.13 Beginners miss Upload; Cancel keeps changes.
- P3.14 Testing means leaving the dialog and building a project config (#240).

**Missing in MobiFlight legacy**
- M3.1 Test an output right where it's configured.
- M3.2 See an input work (#1730, #1408).
- M3.3 A pin overview with notes (wire color).
- M3.4 Undo.
- M3.5 Reorder devices (#1395).
- M3.6 One-click direction swap for encoders and steppers (#1250).

### New

1. **Controller details** → **"Edit device configuration"**, a button at the right of the Devices heading, slides to the **edit view**. Its back arrow returns to the details.
   - Outdated firmware: the edit view opens for looking things up. Everything that changes the configuration is greyed out, and a note offers "Update firmware" (D77).
   - Firmware with a built-in device configuration: the editor shows the devices read-only (#3726 "Firmware with a built-in device configuration").
2. **"Add device"** opens a drawer with the device types, grouped into inputs, outputs and custom devices, with a short description each. A click on a type adds the device and closes the drawer. The button is in the toolbar, or in the note while there are no devices. Types that don't fit are **greyed out with the reason** as a second line (limit reached, not enough free pins, no I2C, no firmware support). → P3.1, P3.2
3. The new device appears in the list, **selected**, with its form on the right. It gets a free name and the first free pins, so it is never without a pin. → P3.3
4. **Pins**: the pin picker lists all pins. Used pins show **the device they're wired to**; picking one shows the conflict, so two pins can be swapped. Pins that can't work for the type aren't offered. I2C devices reserve their I2C pins. → P3.4, P3.6
   - The **Pins view** (toolbar switch on the same page) lists every pin with what uses it, its role and **your note** (e.g. "yellow wire"), filterable. → P3.5, M3.3
   - Idea for the design: pick pins on a pinout picture instead of a dropdown (D20).
5. Per-type settings stay (parity), plus a **Swap direction** button for encoders and steppers. → M3.6
6. **Name** with a counter "n / 16". Problems show under the field after Apply or Test, and the list marks the device with an icon and text. No pop-ups, nothing cut. → P3.9
7. **Test** (outputs, in the form header): uploads pending changes, then sends test values; LED on/off, LCD text, servo or stepper moves. A running project pauses, with a hint. **Inputs light up** when pressed, turned or moved. → P3.14, M3.1, M3.2
8. **Footer**: undo/redo and "3 changes not uploaded" on the left; Discard and **Apply** on the right. Changed and added devices are marked in the list; a removed device leaves the list and counts as a change. → P3.10, P3.11, M3.4
   - Apply: size check first (with "Show longest names"), then progress with steps, then "Uploaded". Apply then becomes Close. Failure: "Try again". → P3.12
   - An empty configuration can be applied.
9. Next device: back to step 2. **Reorder** with drag or "Move up / Move down" in the row's "…" menu. → M3.5 **Remove** from the form header or the "…" menu, without asking; undo brings it back.
10. Leave with the back arrow. With changes not uploaded: "Discard changes?" (Keep editing / Discard changes). If Test already uploaded everything, nothing is asked. → P3.13

Related: D8, D13–D28.

---

## UC4 Give devices meaningful names (the project follows)

**Who and when.** While building, or later while tidying up, with a project loaded that already uses the device.

**What they want.** Rename a device once, and have every config keep working.

**Gains**
- G4.1 Rename freely to keep things tidy.
- G4.2 Certainty that nothing broke.

### MobiFlight legacy

1. Classic settings, select the device, type the new name: pop-ups while typing, long names cut. **P4.1**
2. Upload config (confirm, progress, result).
3. Every config that used the old name is now broken. Nothing says so. **P4.2** Configs store the controller (name + serial) and the device **by name**; input shift register and multiplexer pins are stored as `Name:pin`.
4. The user finds out when the panel doesn't work, then opens each config in the config wizard and picks the device again. **P4.3**
5. Other project files that use the same controller break the same way. **P4.4**

**Missing in MobiFlight legacy**
- M4.1 Seeing which configs use a device, and updating them in one go (#1715, #1728).

### New

1. **Edit page**: select the device, change the name (counter "n / 16"). → P4.1
2. **Apply**. Name problems show under the field and as "n problems – show" in the footer.
3. After the upload, the footer says: **"12 configs in this project still use the old names"** with **"Update configs"**. → P4.2, M4.1
4. "Update configs" changes them all, including derived names (`Lights:3` → `NewName:3`), as **one entry in the project's undo history** ("Renamed device references (12 configs)"). Undo restores the old names in the project; the controller keeps the new name. → P4.3
5. Other project files: not updated. Later, for members with an active subscription: a rename history per controller, and all cloud projects are updated (D30). → P4.4, later

Related: D29, D30.

---

## UC5 Keep the firmware up to date

**Who and when.** After a MobiFlight update, controllers run older firmware.

**What they want.** Update the controllers they choose, knowing exactly what happens, without losing their configuration.

**Gains**
- G5.1 Control over what gets flashed.
- G5.2 Clear progress and result per controller.
- G5.3 A failure costs one retry, not a restart.

### MobiFlight legacy

1. The startup check finds outdated firmware: **pop-up** "Some modules have outdated firmware. Update them now?" **P5.1**
2. Yes updates **all** outdated controllers. No choice, no versions shown. **P5.2**
3. A modal progress window "{name} ({port}) 2/3", all boards at once. **P5.3** Pro Micro boards fail when updated in parallel (#1149). **P5.4**
4. A result window: success or the list of failures. **P5.5**
5. No: the tree shows an "outdated" icon with a tooltip, and editing is blocked ("Editing is disabled due to outdated firmware"). Updating one controller goes through the classic dialog.

**Missing in MobiFlight legacy**
- M5.1 Choosing which controllers to update and seeing the version change.

### New

1. **Notification**: "Firmware update for 3 controllers – MobiFlight 2.5.1 is available." → P5.1
2. "Show controllers" opens the controller list. Each outdated row has **"Update firmware"** and shows its version; the toolbar has **"Update all (3)"**. → P5.2, M5.1
3. One click starts it: an update keeps the device configuration, so there's no confirmation. Each controller gets its own job, with a progress bar on its row. Pro Micros wait for each other; the rest run at the same time. → P5.3, P5.4
4. Result per row. A failed row has "Try again" for that controller only. → P5.5
5. Later: the menu part of "Update all" offers "What's new in 2.5.1", with the release notes grouped by target version and credit for contributors.
6. The edit view of an outdated controller works for looking things up; changes need the update first (D77).

Related: D41, D42, D74, D76, D77.

---

## UC6 Troubleshooting

**Who and when.** "Yesterday it worked, today it doesn't." Rare and stressful.

**What they want.** Find out quickly whether the hardware or the project is the problem, and fix it.

**Gains**
- G6.1 Know within a minute whether it's the hardware or the project.
- G6.2 See the problem in words, with the fix right there.

### MobiFlight legacy

1. Something doesn't work in the sim.
2. Open the classic settings. Problems show only as small tree icons with tooltips (outdated, ignored, busy). **P6.1**
3. Two controllers with the same serial: the second one is **silently left out**, only logged ("Duplicate serial number found"). **P6.2**
4. Fixes sit in the toolbar and right-click menu, unrelated to the problem: reload config, regenerate serial (which keeps the old serial: #3688), reset board, ignore COM port. **P6.3**
5. To check the hardware, build a test config in the project. **P6.4**

**Missing in MobiFlight legacy**
- M6.1 A direct hardware test that separates hardware problems from project problems.
- M6.2 The USB vendor and product ID for support questions.

### New

1. **Controller list**: the status chip shows that something is wrong (in use, not responding, disconnected). Outdated or missing firmware shows its button right in the row. → P6.1
2. **Controller details**: what it is and how to fix it.
   - "In use": "Another application is using the port. Close that application, then reconnect the controller."
   - Update firmware, Install firmware, the Enabled switch.
   - VID/PID are shown for troubleshooting (D56). → P6.3, M6.2
   - Two controllers with the same serial (P6.2) and a fix for "Not responding" are postponed (D64).
3. **Device list**: test the outputs, use the inputs and watch them light up. → P6.4, M6.1
   - Hardware responds: the problem is in the project (configs, presets).
   - Hardware doesn't respond: check pins and wiring in "Edit device configuration".
- "Remove MobiFlight firmware" is **not** a troubleshooting step (D37).

Related: D45, D26–D28, D56, D60–D64, D70.

---

## UC7 Back up, share, replace a controller

**Who and when.** Before experiments, to share a setup, or when a board breaks.

**What they want.** Keep a copy of the device configuration and restore it, on the same or a new board, without breaking projects.

**Gains**
- G7.1 A backup that includes the wiring notes.
- G7.2 Find earlier files without searching the disk.
- G7.3 A replaced board works with existing projects.

### MobiFlight legacy

1. Right-click or toolbar **Save as… (.mfmc)**: type, name, devices.
2. On a new board: install firmware (UC1), then **Open…** and find the file somewhere on disk. **P7.1**
3. Another board type: "The config was created for a {x} board… Open anyway?" Old files without a type get a generic warning. Some files crash on open (#2665); custom device types aren't stored (#1667). **P7.2**
4. The controller is marked changed; Upload config (confirm, progress, result).
5. The project rebinds on load if the new controller has the same type and name.

**Missing in MobiFlight legacy**
- M7.1 Pin notes in the backup.
- M7.2 A list of "your configs".

### New

1. **Edit page**, header: **"Save to file…"**. The file includes devices, pins, **pin notes** and the controller name. The footer confirms "Saved to …"; MobiFlight remembers the file. → M7.1
2. On a new board: UC1 with MobiFlight firmware. When the job is done, the edit view opens by itself.
3. Header: **"Open file…"** opens a **drawer** with **your known configs** (search, "Browse for a file…"). A file made for another board type shows a warning in the list. → P7.1, M7.2
4. **Open** replaces devices and name as **one undo step**; nothing is uploaded yet. → P7.2 (partly)
5. **Apply** uploads. The project binds to the new controller by name on its next load.

Related: D31–D33, D74. A copy of the device configuration inside the project (#1233) is a separate topic.

---

## UC8 Controller settings: name, serial, remove firmware

**Who and when.** Naming a controller, fixing a duplicate serial, or reusing a board for something else.

**What they want.** Change the controller's own settings, separately from its devices.

**Gains**
- G8.1 Name any controller, HID ones too.
- G8.2 Know when a change is saved.

### MobiFlight legacy

1. **Name** in the info panel, only if the firmware supports it; saved with the next "Upload config". **P8.1** Without firmware: read-only "Unknown".
2. Toolbar **Regenerate serial**: runs right away but waits for the wrong reply and keeps the old serial (#3688). Firmware too old → a hint. **P8.2**
3. Toolbar **Reset board**: "Uninstall the MobiFlight firmware? All data will be removed." → flashes the reset firmware.
4. **Ignore COM port**: a comma-separated list, restart required. (Already replaced by the Enabled switch, built.)
5. HID controllers can't be named. **M8.1**

### New

1. **Controller details** (view only) → **"Controller settings"** opens the controller settings, with a back arrow.
2. Fields: **Name** (MobiFlight: uploaded to the controller; HID controller: a label stored on this PC), **Enabled** (acts immediately), firmware version (with "Update firmware" when outdated), serial with **Regenerate serial** (acts immediately, bug fixed), partner links. → P8.2, M8.1
3. Footer: Cancel and **Save** once something changed; only Close while nothing changed. → P8.1
4. **"Remove firmware"** opens a dialog: "Remove the firmware from Overhead panel?", what gets lost, and a red **"Remove firmware"** button next to "Keep firmware".

Related: D34–D37.

---

## Separate topics

They are not part of the controller management, but they reuse its building blocks.

### UC9 Guided onboarding for newcomers (very important)

**Pain in MobiFlight legacy.** Long-time users know what to do; a first-timer gets a startup pop-up, a nested menu, a toolbar and an upload button, with no explanation.

**The flow as described by the product owner** (2026-12-17):
1. **Discovery**: MobiFlight finds a compatible microcontroller board without firmware and offers a walkthrough. Experienced users can say "don't show again".
2. **Explain**: "To use it with MobiFlight, it needs the MobiFlight firmware first."
3. **Pick the firmware** (firmware picker): MobiFlight stock firmware, a partner product, or a community controller. The community option also helps people discover community-built controllers.
4. **"What would you like to do next?"**
   - Partner product: its config loads automatically; the user is all set.
   - Stock firmware: "Do you already have a configuration?" Yes: pick one of **your known configs** (D32) or a file. No: add devices from scratch.
5. **A mini guide per device type**, e.g. "Simple output (LED)":
   - what it is, and that it needs one pin
   - how to wire it to the board
   - "I have connected it"
   - "Which pin did you use?"
   - the **Test** button
- Product owner: "I'm not sure if it's making it like too dumb, but I think that a few users would really appreciate it."
- Built from the same building blocks as the controller management (D47).

### UC10 Discover partner products

- The controller management is where people work with controllers, so it's the right place to tell them about partner products made for MobiFlight.
- The firmware picker's Community products category already helps people discover community controllers.

### UC11 Find bundled configs and aircraft projects

- Partner and community bundles can contain: board definitions, firmware, custom devices, controller configs (`.mfmc`) and **project files for aircraft**, per simulator.
- In MobiFlight legacy, the controller config is reachable but hidden ("Upload default config"); the aircraft projects **can't be found at all**.
- Wanted: the controller details show that the controller comes with bundled content. Later, a second place: when creating a project for an add-on aircraft, offer the matching project files (#1893).
- Careful: nothing links a project file to an aircraft yet.

### UC12 Identify which physical controller is selected

- With several controllers connected, the user can't tell which physical one is selected. In MobiFlight legacy: unplug and replug.
- Idea: "Identify" sends a message to the selected controller so its **RX LED blinks** (D48).
- Related nice-to-have for unclear boards: "plug in the one you mean now", and MobiFlight picks the next controller that connects.
