# Placement rules

Where actions, status and messages go in the controller management. New screens follow these rules until a decision in [decisions.md](decisions.md) changes them (D51).

## Why

The first design drafts put Add, Apply and Discard in a different place on almost every screen. Product owner: "One thing for example that i dont like: The inconsistency about where we put buttons to add a new device, where we are applying or discarding changes."

General UX guidelines don't say where actions go in a desktop editor. So the rules come from where the React app already puts its actions:
- **Config wizard**: the footer shows the undo history and "pending changes" on the left. Cancel appears only when there are changes. The primary button keeps its place; only its label changes (Close ↔ Apply changes).
- **Settings dialog**: sync status on the left, Cancel and Save on the right, a confirmation before discarding.
- **Project form**: Cancel, then Create or Update. Field errors show under the field after a save attempt.
- **Discard confirmation**: "Discard changes?", "Keep editing", a red "Discard changes".
- **Config list**: a "…" menu and a right-click menu per row; commands for the selected rows in the toolbar.
- **Precondition editor**: "Add precondition" opens a menu of types.
- **Project panel**: a back arrow at the top left with an unsaved-changes guard; page commands as quiet buttons in the header.

## The rules

1. **The same frame everywhere.**
   - **Header**: back arrow, title, what you're working on, and commands for the whole area as quiet buttons on the right (e.g. Open file…, Save to file…).
   - **Toolbar**: search, filter, view switch (e.g. Devices/Pins), **Add**.
   - **Content**: the list on the left, the selected item's form on the right.
   - **Footer**.
2. **Save and confirm sit in the footer, bottom right.**
   - The primary button is furthest right and **keeps its place**; only its label changes (e.g. Close ↔ Apply).
   - Discard or Cancel appears only when there is something to discard.
   - Switches that act immediately (e.g. Enabled) stay immediate.
3. **Status of the whole area sits in the footer, bottom left**: undo/redo, pending changes, progress, result, "n problems – show" (jumps to the first one).
   - A field's own error stays under the field.
   - Affected list items are marked with an icon **and** text, never by color alone.
4. **Add sits in the toolbar above the list.** A button below a long list scrolls out of view.
   - While the list is empty, the button is only in the note in the center, like on the start page.
   - It opens a drawer with the types, grouped into inputs, outputs and custom devices, with a short description each. A click on a type adds the item, without confirming.
   - Types that don't fit are greyed out, with the reason as a second line.
   - The new item appears **selected** in the list, with its form. There is no separate "add" page.
5. **Item actions.**
   - Test and Remove sit in the form header, on the right.
   - The list row has a "…" menu and a right-click menu with the same actions, plus **Move up / Move down** (reordering without dragging).
   - Remove never asks; undo brings the item back.
6. **Confirmations.**
   - Leaving with changes that aren't applied asks with the app's discard confirmation ("Keep editing" / "Discard changes").
   - Steps that can't be undone (e.g. removing the firmware) ask in a dialog whose red button **names the action**.
   - No pop-ups for validation, progress or results.
7. **Navigation.**
   - The back arrow at the top left leaves an area. The leave confirmation applies.
   - The X at the top right closes a side panel that holds no edits.
8. **Notifications only for events from outside** (e.g. new controller found, firmware update available). Results of what the user did go to that area's footer, never into a notification.
   - Exception: a background job that finishes while the user is in another area notifies them, and the notification leads back ([D76](decisions.md)).
   - Exception: a result that has no place in the view, e.g. "Saved to Overhead Panel.mfmc", shows as a notification.
