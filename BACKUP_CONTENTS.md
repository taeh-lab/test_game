# Pre-specification Unity backup

This commit preserves the current Assets, Packages, ProjectSettings, Markdown documentation, project skills and tools. It includes imported audio/art packs and dependency files already in Assets, with their existing license files and GUIDs.

Library, Temp, logs, UserSettings, credentials, user saves, local connector configuration, prior ZIPs, Tools/Backups, Tools/Reviews and raw report backups are excluded. Validation summaries are included. BACKUP_MANIFEST.json records captured source bytes and SHA-256 hashes.

Restore the project with Unity 6000.6.12f1. Unity recreates Library and resolves packages. Local MCP credentials must be configured separately. Existing code, settings and resources were captured; gameplay correctness and third-party provenance are not newly certified by this backup.

The original .gitignore is preserved. Documentation, skills and tool paths were explicitly staged for this one-time backup despite its root ignore rules. Review tracking rules before normal ongoing Git development.
Follow-up: main also contains the approved content specification and minimal relic/audio bindings. BACKUP_MANIFEST.json describes the initial backup tag only. See Docs/CONTENT_SPEC_STATUS.md and Tools/Reports/CONTENT-SPEC-a4f56f3623cb47feb38e2e6e186e882d/changes.json for follow-up scope and hashes. No cleanup/deletion was performed.