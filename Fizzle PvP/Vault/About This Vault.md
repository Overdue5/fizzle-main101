# About This Vault

This vault lives inside the server folder (`Fizzle PvP\Vault`) so Claude keeps it up to date.

## How it stays current
- **While we work together:** every time Claude changes the server, it updates the matching notes and today's [[2026-11-04|changelog]] in the same session. The rules are in `Fizzle PvP\CLAUDE.md`.
- **Nightly check:** a scheduled task looks for `.cs` files changed since the last sync (the hidden `.sync-stamp` file). If nothing changed, it stops straight away. If something did, it reads only those files and updates the notes.

## Your part
- Edit notes freely. Claude only changes the parts affected by code changes.
- Write decisions and ideas in [[Sphere Style]] and [[To-Do]]. That's what makes later updates smarter.

Start at [[Home]].
