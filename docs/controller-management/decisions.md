# Controller management: decisions

Why the controller management works the way it does. Each decision has its reason and its date. "PO" is the product owner; quotes are the PO's own words, shortened where marked with "…".

These decisions are the rules for extending the controller management. They stay valid until a new decision revises them. To revise one, add a "Changed" note with the date and the reason, or add a new decision. Numbers stay stable, so a dropped decision leaves a gap.

This document says *what* and *why*. *How* it is built is in the source code.

Related: [use-cases.md](use-cases.md) (the user flows in MobiFlight legacy and new), [placement-rules.md](placement-rules.md) (where actions go).

## Scope and principles

**D1 Terminology.** Use these terms in the UI, code comments and tests:
- **Controller**: the device as a whole. Three types:
  - **MobiFlight controller**: built on a compatible **microcontroller board** (Arduino, Pico …). Say "microcontroller board" only for that hardware base, e.g. when picking the firmware.
  - **HID controller**: gamepad, joystick, yoke, throttle … Say "HID controller", never "joystick".
  - **MIDI controller**.
- **Device**: one part of a controller: button, LED, axis, encoder, display … Devices can be grouped.
- **Controller configuration**: the controller's own settings: name, serial, firmware, enabled, partner or community info.
- **Device configuration**: everything about a controller's devices: which devices, pins, per-type settings, device names, order, pin notes. Not "hardware configuration".
- **Firmware picker**: where the user picks the firmware for a microcontroller board.
- Don't call a controller a "board", "module" or "peripheral".
- Why: the old UI mixes "board", "module", "peripheral" and "joystick" for the same things. PO: "I really don't want to mix terminology across the different types."
- 2026-12-17; "device configuration" instead of "hardware configuration" on 2026-12-18.

**D2 The whole device editor moves to React**, not only the controller list. Arcaze follows later.
- Why: the WinForms settings dialog is the last controller UI, and it is to be deleted.
- 2026-12-15.

**D3 Configuration happens in React, like config items.** The user edits a draft; Apply submits it; the backend stores it and confirms with a state update.
- PO: "I think the configuration logic should move to react because the user interaction happens there … The config item is prepared, and when ready submitted to the backend. The backend stores it and confirms with state update. I would apply the same pattern to the device configuration. I also want to first make changes on a draft clone and then submit on apply changes."
- 2026-12-15. Refined by D4 and D13.

**D4 The definition files drive the options; the frontend decides what to offer.** Board and device definition files describe pins, capabilities and limits. The backend shares them with the frontend. The backend keeps only the checks it already runs during the upload (e.g. config too long).
- Why: that's how the WinForms dialog worked, and moving the rules to the backend brings no benefit. PO: "The logic of presenting the right options to the user should be in the frontend where the configuration happens, based on the definitions that the backend shares with it."
- 2026-12-18.

**D5 No new data model for the UI.** The existing controller data carries what the controller management needs. Extra fields for the UI (connection status, enabled, port, firmware …) exist only at runtime and are never written to project files.
- PO: "I don't want to use a new Dto." and "we already have a pattern … where we have rich set of properties that are shared with the UI but not persisted."
- 2026-12-15.

**D6 Requirements first, layout by a design pass.** Requirements and user flows come first; a separate design pass decides the layout.
- PO: "we should focus on functional and non-functional requirements. I want to add a UX/UI design skill and have it take a look."
- 2026-12-17.

**D7 One generic entry: "Edit device configuration".** It appears for every controller type that supports editing: MobiFlight now, maybe HID later, maybe MIDI. Types without editing don't show it.
- Why: PO: "I would actually like to allow editing on HID controllers in the future too." A MobiFlight-only special case would have to be rebuilt.
- 2026-12-17/18.

## Two levels: viewing and configuring

**D8 Two levels of the same controller.**
1. **The result view**: one view for all controller types. It shows the devices the way configs and profiles use them. Inputs light up and outputs can be tested here.
2. **The device configuration**: the firmware devices of a MobiFlight controller, by component (output shift register, input shift register, multiplexer …), with their pins. It doubles as **documentation** of the wiring.
- Why: an input shift register is one thing to configure but 16 buttons to bind. An edit button per device alone doesn't work: `Lights:3` can't be edited by itself; its shift register "Lights" can.
- PO: "this is the result. This is really the controller and all the capabilities that it has … And then the other level is, oh, now we're customizing the hardware configuration."
- 2026-12-17.

**D9 The result view grows later:** rename a device's label, logical groups of devices (e.g. one Arduino driving several panels), more sorting and grouping options.
- 2026-12-15 and 2026-12-17.

**D10 Where a device is wired belongs to the device configuration, not to the device list that configs bind to.** That list stays the same for all controller types. Adding a "parent" to every device was tried and reverted. **Groups** (a POV hat, a multi-position switch) are a separate, logical concept.
- PO: "Parent is currently an hardware implementation / configuration detail … For a hid controller for example, I really don't care what electronic components they are using. But we care for MobiFlight controllers. But it only really matters when working with the hardware configuration."
- 2026-12-16.

**D11 Output shift registers show as single outputs in the result view.** This is a quick win. The proper fix is its own change: "mix and match outputs", where one output config can drive regular outputs and shift register pins together, with a config migration.
- PO: "showing them right here might be only a temp solution but i think it is a quick win … that proper fix should become its own PR with config migration steps etc"
- 2026-12-16.

**D12 Two independent orders; configs reference devices by name.**
- The order of the device configuration is stored on the controller and changed in "Edit device configuration".
- Sorting and grouping in the result view is a display choice. A "configuration order" option there can link the two.
- Configs and profiles always reference a device **by name**, never by pin or position.
- PO: "an actual project profile for a controller should always be referencing by name and not by pin ID or pin position."
- 2026-12-17.

## Edit session

**D13 One edit-session model, no separate "interactive mode".**
- Every change (add, remove, edit, reorder, pin note) is an undo step of the **edit session**: from entering "Edit device configuration" until leaving it.
- **Uploading is a sync point.** Test and Apply upload the current state when it differs from the controller. Uploads don't clear the history.
- **Undo never writes to the controller.** Ctrl+Z after an upload only changes the edit state. The page then shows "not uploaded", and the next Test or Apply uploads it.
- **Discard** goes back to the state the session started with. If something was uploaded meanwhile, Discard uploads the start state again.
- Typing in one field is one undo step, like the undo history of the config wizard.
- Why not upload every change: one upload is upload + reset + reload, which takes a few seconds, and it writes the controller's memory each time. Undo that writes to hardware would surprise users.
- 2026-12-18.

**D14 Removing a device never asks; undo brings it back.**
- PO: "we will integrate with our undo-history so it will be possible to recover that."
- 2026-12-17.

**D15 "Reload config" is dropped.** Discard does the same in the session model.
- 2026-12-17.

**D16 Leaving with changes that aren't uploaded asks first** (fixes #3161, where Cancel keeps the changes).
- 2026-12-18.

## Devices and pins

**D17 Pins: everything visible, swap directly.**
- All pins are offered. A used pin shows the **name of the device** it's wired to.
- Picking a used pin shows the conflict, so two pins can be swapped directly (#573).
- Pins that can't work for the device type aren't offered (analog, PWM, I2C, board exclusions: #1766, #1665, #2340).
- PO: "used pins show the name of the device that they are wired to. that would be helpful."
- 2026-12-18.

**D18 Pin information is stated as needs; the design decides the layout.** The user must be able to: find what uses a given pin; see which pins are free; add a note per pin; see each device's pins with their role (e.g. latch).
- PO's suggestion for the design: one combined device and pin list, filterable by pin. "not sure if we'd like to sort by pins... but we might want to filter by pin."
- 2026-12-18.

**D19 Pin notes (e.g. wire color) are stored per controller serial in the app settings, and in the `.mfmc` file.**
- Why: the controller's memory is too small. The settings can be synced to the cloud later; the file carries the notes in backups and partner bundles.
- PO: "for documentation it is more important to know what pin it is, and maybe also have something like a description … the color of the wire."
- 2026-12-17.

**D20 Pin information is text, not a picture of the board.** A **default pinout schematic** as another way to *pick* pins is an idea for the design. The board definitions have no pin positions yet.
- PO: "it would actually be pretty cool to use a default pinout schematic as an alternative to a drop down."
- 2026-12-17/18.

**D21 Direction: a dedicated button for encoders and steppers, which swaps the pin order underneath** (#1250).
- PO: "direction swap is through swapping pin order … the dedicated button for direction change is a good solution."
- 2026-12-18.

**D22 Names are checked when the user leaves the field, like the other text inputs in the app.** A wrong name stays in the field, with a red border and a message below it. We never replace what the user typed with an older value. Apply and Test upload nothing while a name is wrong; they open the first device with a problem. Max 24 characters, none of `: . ; , # / |`, unique on the controller. No pop-ups, no silent cutting (#342). A live "n / 24" counter is fine.
- PO: "should follow form validation practice from other parts of the application."
- 2026-12-18. **Changed 2026-12-23:** checked on leaving the field, not only after a save attempt, and the typed text always stays. PO: "We cannot just replace something that I just typed with an old value from earlier."

**D23 The multiplexer is rebuilt together with its refactor (#1193)**, as part of adding and removing devices.
- PO: "The multiplexer is such a bad implementation. We have an issue to refactor it."
- 2026-12-18.

**D24 I2C devices take their I2C pins visibly**, so nothing else can use them (#1459). I2C devices get an address picker.
- 2026-12-18.

**D25 Apply: size check before the upload, progress and result on the page, no pop-ups. An empty configuration can be applied** (#1224).
- 2026-12-18.

## Test

**D26 Outputs get a Test button; inputs always light up when used.**
- Outputs: an LED toggles, an LCD shows a test text, a servo or stepper moves. Sensible test values per device type.
- Inputs (buttons, encoders, analog inputs) can't be triggered from the screen. They **always** light up in the device details when pressed, turned or moved, with the event (e.g. pressed, released). They need no Test button.
- PO: "buttons or potentiometers and encoder should always highlight when we are using them... because that is basically the default behavior of the device details."
- 2026-12-17/18.

**D27 Test works in the result view (all controller types) and in "Edit device configuration".** In the edit session, pending changes are uploaded first, then the test runs.
- Why: confirm "this device works at the hardware level" right after adding it, and for troubleshooting: if it works here, the problem is in the project.
- PO: "for troubleshooting, it would be just very, very nice to go inside the controller management view … and then immediately have an option to say, let's verify that this device really works correctly."
- 2026-12-17.

**D28 Test while a project runs pauses the project**, and resumes it when the user leaves the test or the page. A hint says the project is paused.
- Why: otherwise the running project immediately overwrites the output being tested.
- 2026-12-17.

## Rename

**D29 Basic rename (everyone): the loaded project follows.**
- After renaming a device that the loaded project uses, MobiFlight offers to update the project's configs. Derived names change too (`Lights:3` → `NewName:3`).
- The update is **one entry in the project's undo history**, e.g. "Renamed device references (12 configs)". Undo restores the old names in the project; the controller keeps the new name.
- Only the loaded project. Other project files are not touched.
- PO: "the basic rename is available. The currently opened project will be updated."
- 2026-12-17/18.

**D30 Rename sync for members comes later.** Members with an active subscription get a stored rename history per controller, and all their cloud projects are updated. This needs cloud project storage, which doesn't exist yet.
- PO: "for members with subscription we store the rename information and update all projects that are stored in the cloud."
- 2026-12-17.

## Files

**D31 `.mfmc` files: save and open, now with pin notes.** Opening replaces the edit state as **one undo step**; Apply uploads it. A file made for another board type gets a warning. The file also restores the controller name, so a project rebinds to a replacement controller on load.
- 2026-12-18.

**D32 MobiFlight remembers your `.mfmc` files** (where you saved or opened them) and offers them as "your configs" when opening. The onboarding wizard can reuse this later ("start from scratch or use one of your own").
- PO: "we could remember where the user has saved their mfmc files and then also offer them a list with theirs."
- 2026-12-18.

**D33 Keeping a copy of the device configuration inside the project (#1233) is a separate topic.**
- 2026-12-18.

## Controller configuration

**D34 The controller configuration is separate from the device configuration.** Name, enabled, serial, firmware and partner links are not part of the device edit session.
- 2026-12-18.

**D35 Controller name.**
- **MobiFlight controller:** the name lives on the controller, so renaming means uploading it, separately from the device configuration.
- **HID controller** (and MIDI): the device has no name of its own, so a **custom name label** is stored in the MobiFlight settings, later in the cloud.
- When the MobiFlight name is uploaded is up to the design. PO: "The UX design skill should decide that."
- 2026-12-18.

**D36 Enabled is stored only in the app settings and acts immediately.** No upload.
- 2026-12-18.

**D37 Regenerate serial stays (its bug #3688 gets fixed). Remove firmware stays as a plain controller action with a confirmation, for reusing the board. It is not a troubleshooting step.**
- PO: "last resort - i dont really see where that would be a troubleshooting solution."
- 2026-12-18.

**D72 The board definition says whether the device configuration can be edited.** Some firmware has its device configuration built in, and that firmware rejects every uploaded configuration. A flag in the board definition, next to the one that says whether MobiFlight can install the firmware, turns editing off for such boards. Then "Edit device configuration" (D7) isn't offered, and nothing is uploaded. The firmware doesn't report it; the definition decides, like every other option (D4).
- PO: "it has to be controlled via the definition json"
- 2026-12-19.

## Firmware

**D38 The firmware picker.** "Install firmware" always opens it. Three categories: **MobiFlight firmware**, **Partner products**, **Community products** (this also helps people discover community controllers). Microcontroller boards are shown with **pictures** and a small guide. If MobiFlight already knows the board type, the controller details show it right away.
- PO: "Let's call it firmware picker: if MobiFlight already can determine the type of microcontroller board - then the controller details should show that information right away. On clicking upload firmware, the firmware picker always pops up and shows the categories."
- 2026-12-17/18.
- Changed 2026-12-20, with the partner and community firmware: the drawer only shows the categories that have firmware for this board, and no tabs at all if only MobiFlight firmware fits. Partner products are grouped by brand (the project of the board definition). Community products are one list.
  - PO: "partner boards should have sections by partner brand and then their options."

**D39 Unclear boards are identified by picture in the same picker** (#3509). "We're not sure which board this is. Does it look like this, or like this?"
- PO about MobiFlight legacy: "the wording is like ambiguous ports found or something, like it's very, very bad … everything in text, and later there's only a drop-down."
- 2026-12-17.
- Changed 2026-12-20: the firmware tiles show the board pictures, which covers this; no separate picture step. Boards that share a firmware share one picture.
  - PO: "how would a user not know which board they have if we have these great pictures?"

**D40 With only one fitting firmware, the picker looks the same, that option is preselected, and the user confirms.** The confirmation shows what gets flashed: controller, firmware, version.
- 2026-12-18.
- Changed 2026-12-21: the install drawer has no summary line next to Cancel and Install. The drawer header shows the controller, the collapsed firmware tile shows the firmware and its version, and the selected device configuration sits right below (D74).
- PO: "everything is like super visible at one glance, and it's just super repetition, and it makes the layout jump when the lines are very long and wrapped three times."

**D41 One discovery and update mechanism, with notifications instead of pop-ups.**
- "New controller found" and "Firmware update available" become notifications, at startup and while running.
- Nothing is flashed until the user has seen which controller, which firmware and which version change.
- Scope: microcontroller-based, MobiFlight-compatible controllers (stock, partner, community). HID controllers are out: there's no firmware mechanism for them.
- PO: "it is a pop-up screen and people tend to click without reading … I have seen people brick, not really brick because it was always recoverable, but that they update a controller and then say, oh, that was actually not intended."
- 2026-12-17.
- **Changed 2026-12-19:** updates need no confirmation. "Update" and "Update all" are deliberate clicks, not prompts, and an update is safe: the firmware has always read older device configurations. The release notes are reachable next to the update action (e.g. the menu part of a split button, "What's new"), never as a dialog in between. Installs are still confirmed in the drawer (D74).
  - PO: "I don't think that update all needs a confirmation dialog, because I believe that it is an extra button. It is a deliberate action" and "I either want to go with the latest or I don't want to go with the latest. Period."
  - PO on the release notes: "You want to show the release notes before you update so that people, if they are on the fence, […] get excited and they update. And on the other hand, I like the simplicity of just hitting that one button and say, go for it".
- **Changed 2026-12-21:** the setting "Scan for compatible boards and upload latest firmware" goes away. In MobiFlight legacy, startup offered installs and updates in pop-ups, which stalled it. On OK, the settings dialog opened and flashed the boards automatically, even though MobiFlight can't tell the ambiguous boards apart (Mega, Nano, Uno). The non-blocking notifications replace all of it, and installs and updates start only in the controller management. A disabled board shows no "New controller found"; "Firmware update available" shows until the controller is updated.
  - PO: "We're not making any assumptions, and we don't auto update."

**D42 Update several controllers at once.** All outdated ones preselected, any can be unticked, version change per controller, progress and result per controller. Parallel where possible; Pro Micros one after another (#1149). The device configuration stays on the controller.
- 2026-12-17/18.
- **Changed 2026-12-19:** update one controller with its own Update button, or all outdated ones with "Update all". There's no selection and no "Install all"; each update runs as a job (D74).
  - PO: "update all or one by one. I think that's great to get started."
- PO: "A firmware update is independent from the device configuration […] Update firmware just installs the firmware." 2026-12-21.

**D43 Ready-made configs load automatically** once the firmware is installed and the controller is identified as a specific partner or community product. The user doesn't pick it.
- PO, rejecting a "review first, then Apply" proposal: "i think that's a step back. The user should not even have to select the default config."
- 2026-12-18.
- **Changed 2026-12-19:** with several bundled configurations (e.g. the captain and first officer side of a panel), the user picks one (D74).

**D44 The avrdude path is no longer a user setting**; the copy bundled with MobiFlight is used.
- PO: "the path doesn't have to be configurable. so we can drop it from the settings."
- 2026-12-15.

**D74 Installing firmware: ask everything first, then one job runs the steps.**
- A drawer gathers every choice before anything is flashed: which board (only if MobiFlight isn't sure), which firmware, which device configuration, and a confirmation of what gets installed. One bundled configuration needs no question; with several, the user picks one.
- Confirming closes the drawer and starts one job for that controller. The job runs its steps one after the other; a step runs only if the step before it succeeded. Progress and result show on the controller's row and in its details.
- The steps are reusable: install = firmware + device configuration; update = firmware; Apply in the edit view = device configuration. Boards whose configuration is built into the firmware (D72) skip the configuration step.
- Each confirmation starts its own job, so several controllers can be installed one after another without waiting, and without an "Install all". Pro Micros wait for each other (#1149). "Update all" starts one job per outdated controller.
- Picking a ready-made configuration in the edit view (bundled, your known configs or a file, D32) happens in a drawer too.
- PO: "I like the reusability of the steps. That when you upload like firmware installation and device configuration upload are two different things. Yes, they can go together, but they can also go individually." and "If we need something from you, like you have to help us take a choice, we ask you. If there's only one option, we don't have to ask you."
- PO: "We gather all the input configuration settings and whatnot, and then once everything is provided by the user […] we have one job, and the job has different steps, and they run one after the other, and only if […] the predecessor […] actually was successful."
- 2026-12-19.
- **Changed 2026-12-20:** the device configuration step has these options:
  - **Build your own**: no predefined configuration. Offered unless the board definition turns it off, e.g. for a finished partner product; preselected wherever it's offered; the user switches actively to a predefined configuration.
  - **A predefined configuration** that the board definition lists, for every firmware type. The first one is preselected; with several, the user can pick another. Example: the prototyping board from the MobiFlight shop runs MobiFlight firmware and ships four predefined configurations, one per board version.
  - Later: your own `.mfmc` files as more choices for MobiFlight firmware. Not needed for the first version: "Build your own", then load the file in the edit view (D32).
  - PO: "for the stock firmware it must be an option so start from scratch. For firmware for finished partner products, there must be an option to hide the option to start from scratch."
  - PO on the board definition flag: "we have the use case that somebody builds a custom firmware that ships with custom devices. And it is still up to the user to create his individual definitions. Only those “finished” partner products really benefit from removing the option."
  - PO on the prototyping board: "we ship a predefined device config so that the user doesn't have to set it up manually […] we never pre-select it for the user, even if there was only one... but we have 4 already."
- **Changed 2026-12-20, after the first drawer:** how the drawer shows the device configurations:
  - The section only appears when the selected firmware ships at least one predefined configuration. Without one, the controller starts with "Build your own", and there's nothing to ask.
  - "Build your own" first, then the predefined configurations right away, in the order of the board definition. No extra choice "Use a predefined configuration" and nothing to expand. The board definitions in the repo show why: of 30, 18 have none, 5 have one, 4 have two (e.g. Captain and First Officer), and only the two Mega definitions have five.
  - The list has the label "Predefined configurations", in the style of the device type groups in the details (smaller than the section headline). It shows whenever there are predefined configurations, so it also works directly under the section headline when "Build your own" isn't offered.
  - A configuration with `"Featured": false` in the board definition goes into a collapsed "More configurations" area. A missing attribute counts as featured, so existing definitions show everything. The two v2.1 configurations of the Mega set it to false.
  - The configurations aren't grouped by source: the firmware already says where they come from (MobiFlight, partner or community), and a configuration always ships with its firmware's board definition.
  - Canvas board 8 still shows the extra choice; this replaces it.
  - PO: "i don't want to necessarily display the 5 configs for the mega that only 10% of the user care about, and where 2 of them are already marked as legacy." and "i would use something like "featured" and when set to false they go into a "more"".
- **Changed 2026-12-21:** how the drawer leads from the firmware to the device configuration:
  - No firmware is preselected while more than one fits the board, across all tabs (D40). A single fitting firmware stays preselected.
  - After the user picks a firmware, the list collapses to that tile, so the device configuration sits right below it. The tabs and the tab's intro text stay, with the tabs disabled, so the layout doesn't jump. A "Change" button opens the list again on the tab of the chosen firmware; it only shows when more than one firmware fits.
  - The device configuration section only shows once a firmware is selected. Its first option is preselected: "Build your own" where it's offered, otherwise the first predefined configuration.
  - Install is enabled once both choices are made.
  - Why: a long list of partner products pushed the device configuration out of view.
  - PO: "right now mobiflight is pre-selected from the beginning. That would have to change... and then we could collapse after the user made a choice." and "Device Configuration should not show anything until the user has selected a firmware."
  - PO: "a change button also only if there are really more than 1 options." and "The first option can be pre-selected... that should be the rule. If that is BYO - then its BYO".
  - PO: "I would not remove the tabs row and the tab page text to prevent the layout jump […] the tabs should simply be disabled."
- **Changed 2026-12-21:** without a predefined configuration, the device configuration section still shows, with "Build your own" as the only option, preselected. This replaces "The section only appears when the selected firmware ships at least one predefined configuration".
  - Why: the user sees what gets installed, and that the edit view comes next.
  - Firmware with its device configuration built in must not offer "Build your own"; that needs a flag in the board definition, see #3726.

**D75 "New controller found" opens the details of that controller.** The user then chooses: "Install firmware" opens the install drawer (D74), or the Enabled switch disables it, for a board that's not meant for MobiFlight.
- PO: "it will open the controller management view, opens the detail view, and then it's gonna be showing something like install firmware […] because we want to leave the user the choice to say, ignore this one."
- 2026-12-19.

**D76 A firmware job runs as a whole, shows its progress, and ends where the user can continue.**
- It can't be stopped once confirmed. If a step fails, the steps after it don't run; nothing is rolled back, and the result says which step failed, with "Try again".
- A progress bar shows the steps on the controller's row and in its details, like the progress bar in MobiFlight legacy.
- While a job runs, the controller's row shows only its picture, name and type, plus a progress bar and the current step in words. Nothing in the row can be changed until the job ends. Clicking the row still opens the details, which show the same progress.
- When it's done, and the user is still on that controller's details: MobiFlight switches to where they continue: "Edit device configuration" for MobiFlight firmware without a configuration, otherwise it stays in the details.
- When it's done, and the user is elsewhere: a notification ("Overhead panel is set up and ready to use") leads to that same place.
- PO: "if the user is on that page and we have a hook and then we receive the notification that we're now finished 100%, all steps have run through, then we can also automatically switch to the right view."
- 2026-12-19.

**D77 With outdated firmware, the device configuration can be viewed but not changed.** "Edit device configuration" still opens, so the user can look up devices and pins, e.g. while troubleshooting. Everything that changes the configuration is greyed out, with a tooltip that says why: Add device, Remove, Move up and Move down, dragging to reorder, Open file, the device forms and Apply. A note says why, with an "Update firmware" button that starts the update job. When the job is done, editing works again.
- Greyed out rather than hidden, so users see what they can do once the firmware is updated.
- PO: "restrict the user from any modifications … you can inspect, e.g. for trouble shooting and finding the right pin number, but no editing at all which makes it simpler and doesn't require us to update while maintaining the changes of the draft." and "all buttons to add, remove or modify position etc are not available"
- 2026-12-19.

**D78 Each flash method is its own implementation in MobiFlight, and the board definition picks it.** Today there are two: avrdude (Arduino boards) and copying the firmware onto the board's USB drive (Pico). A new flash tool, e.g. from a partner, is added as code and goes through the usual review. The board definition only says which method a board uses, with which settings. There is no generic "run this program with these arguments" in the board definition: board definitions also come from community bundles, and those must not be able to run programs on the user's PC.
- PO: "let's keep it specific... so that even makes more sense and is more secure because it goes through a manual review process"
- 2026-12-19.

**D79 A firmware job only blocks editing its own controller.** The controller management isn't modal. The user can move around freely and edit other controllers. The edit view of the controller the job runs on still opens, but it is read-only until the job is done, whether the job updates the firmware or uploads the device configuration.
- PO: "users can roam around, and if they want to upload a configuration change while it is currently uploading already, this […] device configuration upload button has to be disabled while it's uploading. Anything else, it doesn't matter."
- **Changed 2026-12-22:** before, only Apply was disabled during a job. Read-only is simpler: the draft can't change while it is being uploaded. PO: "while it is uploading the config change, we cannot make changes … At least not in version 1. That's totally fine."
- 2026-12-21, changed 2026-12-22.

## Troubleshooting

**D45 Problems are said in words, with the fix next to them**: in use by another application, outdated firmware → Update, no firmware → Install, disabled → Enabled switch, **two controllers with the same serial** → both shown, "Regenerate serial" on one. In MobiFlight legacy, the second one is silently left out and only logged.
- 2026-12-18. Narrowed by D60–D64 and D70.

## Other topics

**D46 Separate topics and a "later" list.** Separate: onboarding wizard (very important), discover products, bundled content and aircraft projects, identify a controller. Later: definitions via an API, cloud project storage, rename sync for members.
- PO: "it should become separate topics. I just want to provide us with the big picture so that we are aware and can discover links between these topics."
- 2026-12-17/18.

**D47 The onboarding wizard reuses the building blocks of the controller management** (firmware picker, device form, Test). It only adds the guided order and the explanations. Experts use the same parts directly.
- 2026-12-17.

**D48 "Identify" (blink the RX LED of the selected controller) is a separate topic.**
- 2026-12-18.

## Design

**D51 Placement rules.** Where actions, status and messages go is fixed in [placement-rules.md](placement-rules.md). They were derived from where the React app already puts its actions, because the first drafts put Add, Apply and Discard in different places on every screen. PO decision inside them: **Add sits in the toolbar above the list.**
- PO: "One thing for example that i dont like: The inconsistency about where we put buttons to add a new device, where we are applying or discarding changes."
- 2026-12-18.

**D73 "Edit device configuration" is a navigation button, aligned to the right in the heading of the Devices section in the details.** It leads to the edit view's own route, so the view can be linked to and the leave confirmation applies when navigating away. Moving between views slides forward and back; "reduce motion" turns that off.
- PO: "it is a navigatrional button, so we want a route for it." and "i would love to have these page transitons where you basically swipe from one screen/view to the next, and back."
- 2026-12-19.

## Controller list and details

**D53 The controller details slide in from the right, so the controller list stays visible.**
- PO: "the view should be implemented as route with a slot and we should slide in a container from the right so that the controller list is always visible."
- 2026-12-15.
- **Changed 2026-12-19:** this applies to viewing. "Edit device configuration" opens its own view at full width (D73); the back arrow returns to the details. Condensing the layout comes later.

**D54 Serials, not names. Remember every controller ever seen. One Enabled concept for all controllers; an ignored COM port is simply a disabled MobiFlight controller.**
- PO: "We definitely want to switch everything over to serials. Serials are staying stable." and "Only controllers that have been seen once can be displayed as disconnected."
- 2026-12-15.

**D55 Connection status: Detected, Disconnected, In use, Not responding, shown as chips for now.** "Detected" instead of "Connected", because the Enabled switch already says whether MobiFlight uses the controller. PO's idea for later: a small status dot (grey = disconnected, green = connected); "let the UX team figure it out."
- 2026-12-16.

**D56 The USB vendor and product ID (VID/PID) are shown for troubleshooting.**
- PO: "switch to VendorId and ProductId because we want to show that for troubleshooting anyways."
- 2026-12-16.
- **Changed 2026-12-22:** VID/PID no longer identify the board on an ignored port. A disabled MobiFlight board is shown at the port it was last seen at.

**D57 The HID and MIDI support switches sit in the page header, on the right, for now.** PO: "We likely will be moving them later."
- 2026-12-15.

**D58 Translations:** labels used across the app are shared; everything specific to the controller management has its own translations. Every text in English, German and Spanish.
- 2026-12-15.

**D59 The classic settings dialog stays reachable until everything is migrated** ("Open classic controller settings"). A WinForms tab goes away once the controller management fully covers it.
- 2026-12-16.

## Problems in words

**D60 The firmware fixes are buttons that open the classic controller settings for now.** "Update firmware" (firmware outdated) and "Install firmware" (compatible board, detected and enabled) open the classic settings with that controller selected, until the new firmware flow replaces them. There is no button for "In use" (the user closes the other application), disabled (the Enabled switch is the fix), "Not responding" and duplicate serials (D64).
- PO: "in my opinion, we can add buttons already and simply open the classic controller settings with the controller selected (which should be possible) for now."
- 2026-12-18; buttons instead of a hint only on 2026-12-19.
- Changed 2026-12-22: the new firmware flow is here. "Update firmware" starts the update job, and "Install firmware" opens the install drawer (D74–D76).

**D61 The controller list shows that a problem exists; the details say what it is and how to fix it.** In the list, the status chip shows the problem (with a warning icon for "In use" and "Not responding"). A firmware update or install is offered right in the row as a button (D65). A firmware icon next to the name was tried and dropped: the type chip already says "Compatible controller", and an icon without a function doesn't help.
- PO: "Why don't we only show that a problem exists and then we click on the controller and see more details there, e.g. how to solve it, or a button."
- PO: "Also the icon without any function is weird... either this is a quick access to the install firmware or we can just leave it out. But honestly, I would try the button there..."
- 2026-12-18; changed 2026-12-19.

**D62 The firmware state of a MobiFlight controller: current version, latest version, update available.** Runtime only, never saved (D5). "Update available" uses the same check as the classic startup prompt, so both UIs call a firmware outdated in exactly the same cases. Development and pull-request builds never count as outdated. The details show the version.
- PO: "i prefer to have current and latest so that we can display that values in the UI, and like you said, we can compare and tell whether an updated makes sense.. we can also determine it in the backend and add a property like update: true"
- 2026-12-18.

**D63 VID/PID are shown in the info section of the controller details** (D56).
- PO: "VID/PID will go to controller details where the info section is."
- 2026-12-18.

**D64 Postponed: two controllers with the same serial, and the fix for "Not responding".** Duplicate serials are rare. "Not responding" is a connection status, so its hint belongs in the Status row once we know what to tell the user.
- PO: "Postpone the two controllers with same serial... it is a rare problem... don't spend time on it now." and "Not responding... we keep that use case of what to do for later."
- 2026-12-18.

**D65 Controller list row: name on the first line; status chip, type chip and port on the second; quick actions on the right.** The status chips line up under the names. The quick actions are the firmware button (a quiet button, only on rows that can be updated or installed) and the Enabled switch, which keeps its own slot so the switches stay aligned.
- PO: "I would also suggest to put the status of the controller next to the name, or in a second line below. Then these status labels are all aligned nicely. Also the type of controller should sit inside a chip. And then we have the quick action elements all on the right side."
- PO: "i want the actual install firmware button, like we got it on the controller details. The button can use a different style, eg. ghost."
- 2026-12-19.

**D66 All chips use the same neutral style**, for status and type, in the list and in the details. A different color or style only where it carries a definite meaning.
- PO: "all chips/badges should be using the same style. the grey they are using is fine." and "I would repeat the pill style for the status..."
- 2026-12-19.

**D67 A container's highlight stays lighter than the hover of the controls inside it.** Rows and device tiles used the same grey for hover as a quiet button, so the button's hover disappeared on a highlighted row. The app uses many different highlight strengths; a design system is to define them (#3722).
- PO: "The clash with bg-accent is terrible."
- 2026-12-19.

**D68 Every icon has a tooltip, so users can learn what it means.** An icon without a function that repeats a label is left out.
- PO: "icons always should have a title so that a user can learn their meaning."
- 2026-12-19.

**D69 Firmware action icons: a circle with an arrow up for update, a circle with an arrow down for install.** The same icon appears wherever that action is offered: in the list, in the details, and later in a notification. A rocket remains a candidate for the headline of the "New controller found" notification (D41), not for the install action. The UX/UI team may adjust the icons.
- PO: "the firmware upload button should rather be like the update an icon arrow, or maybe on the firmware install it could be the icon arrow down. […] It might be working for the notification toast, where we say, hooray, compatible hardware detected. There it makes sense, but not for the install of the firmware."
- 2026-12-19.

**D70 "In use" is explained in the details:** "Another application is using the port. Close that application, then reconnect the controller." The hint sits under the status chip. MobiFlight tries a port only once, when it appears (at startup or when plugged in), and doesn't retry, so the user has to reconnect the controller. Showing which application holds the port is an idea for later; it needs elevated rights, so it would sit behind a button.
- PO: "we won't reconnect. we only would try it once." and "I think it reads better if we repeat "application" […] Close it could otherwise sound like closing the port."
- 2026-12-19.

**D71 The controller details have no device count; compatible controllers have no Devices section; long serials are cut off.** The count was redundant: each device section shows its own count in its heading. Controllers without MobiFlight firmware can't have devices, and their Firmware row already says what to do. The serial is cut off on one line and shows in full as a tooltip.
- PO: "I thought I would want to add the total count to the device section instead but we show it for every section. So i think that's fine." and "the serial number should actually truncate.... it is not sooooo important."
- 2026-12-19.
