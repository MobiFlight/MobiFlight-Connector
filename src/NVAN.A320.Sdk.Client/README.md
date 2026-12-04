# NVAN A320 Professional SDK client (vendored)

Unmodified copy of `src/Client` from https://github.com/nvan/a320-professional-sdk (commit ed2a609, SDK version 1.1.12), MIT license (see `LICENSE`).

MobiFlight uses it in `MobiFlightConnector/NVAN/NvanCache.cs` to talk to NVAN A320 Professional *Systems* over its WebSocket dataref API (`ws://<host>:8080/api/ws`).

To update: copy `src/Client/*.cs` and `src/Client/Internal/*.cs` from the SDK repository over the files in this folder.
