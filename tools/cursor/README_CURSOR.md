# Dungeon Sovereign — Cursor project configuration patch for Atlas v2
Copy `.cursor` into the repository root, not `.local`:
`%USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN`.
Cursor production also needs the same rules in its isolated clone `DS_CURSOR_U09`.
Use `Install-CursorRules.ps1` with `-Apply` only after review. Default is dry run. Existing files are never overwritten, even if different; review conflicts manually. No Git commits, MCP changes, global settings, or Unity startup.
If both roots are open in one multi-root workspace, close the main root and use the isolated clone to avoid duplicated rules and accidental writes.
The patch deliberately uses shared `.agents/skills` rather than duplicating skill definitions. If the local Cursor version does not discover these, check Settings/Customize and refer to them explicitly; do not blindly copy conflicting skills.
MCP is already configured by owner: no `mcp.json` is supplied. Verify Unity/Blender target isolation separately.
Rules are instructions, not a sandbox or hard permission enforcement. For Grok use read-only/Ask mode if available and deny write/terminal mutation approvals. Start a fresh session when switching modes.
Commands: `/ds-start-premium`, `/ds-start-audit`, `/ds-handoff`, `/ds-status`. If command discovery fails, open the relevant markdown file and ask Cursor to follow it.
Official references: https://cursor.com/docs/rules and https://cursor.com/docs/skills .
