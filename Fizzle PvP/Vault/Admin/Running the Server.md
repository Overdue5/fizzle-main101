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
| Saves | `Distribution\Release\Saves\` |
| Logs | `Distribution\Release\Logs\` |
| UO data files | `C:\Users\alber\OneDrive\Desktop\7.0.20.0` |

## Gotchas
- `Data\bodyTable.cfg` must sit next to `RunUO.dll`. Without it every `Body.IsHuman` check fails (paperdolls, equipment, hair, potion animations break).
- Any code change needs a rebuild, so restart through `run.bat`.

## Backups
- [ ] Decide on a backup routine for `Saves\` (see [[To-Do]]).
