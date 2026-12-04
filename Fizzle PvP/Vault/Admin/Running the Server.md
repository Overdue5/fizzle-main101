# Running the Server

#admin

## Start
Double-click `run.bat` in the server folder. It:
1. Checks the .NET 8 SDK is installed.
2. Builds `RunUO.sln` in **Release** (so script *and* core changes are picked up).
3. Starts `Distribution\Release\RunUO.dll`.
4. If the server crashes it asks whether to restart.

## Folders
| What | Where |
|---|---|
| Build output | `Distribution\Release\` |
| Live world save | `Saves\World\` |
| Backups (automatic + crash) | `Saves\Backups\` |
| Logs (commands, crashes, spawns) | `Saves\Logs\` |
| UO data files | `C:\Users\alber\OneDrive\Desktop\7.0.20.0` |

## Gotchas
- `Data\bodyTable.cfg` must sit next to `RunUO.dll`. Without it every `Body.IsHuman` check fails (paperdolls, equipment, hair, potion animations break).
- Any code change needs a rebuild, so restart through `run.bat`.
- Everything the server writes goes to the top-level `Saves\` folder (`Core.SavesRoot`, found by walking up to `RunUO.sln`), so rebuilds never touch it. On start, `run.bat` moves any old `Distribution\Release\Saves`, `Backups`, `Logs` and loose `*.log` files into it. If `Saves\World` already has a save it leaves the old folder alone and warns.

## Backups
- [ ] Decide on a backup routine for `Saves\` (see [[To-Do]]).
