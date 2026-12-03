---
name: docs-api-sync
description: Combined entry for the backend's end-of-phase sync - runs docs-sync (prose docs in docs/backend/ and, if needed, the root README/CLAUDE.md) and then api-collection-sync (bruno/ and postman/ collections regenerated from Core.Api/Controllers), in that order. Use when asked to "sync everything", "update docs and the API collection", or at the end of any backend change that adds, changes or removes an endpoint, entity, permission or config key. A request naming only one ("update the docs", "sync the Bruno collection") should call that single skill directly. Neither part needs a running server. Backend only: the React client's contract sync is the api-client-sync / docs-api-sync pair under Core.Client/.claude/skills.
---

# docs-api-sync

A thin combined entry. It holds no sync logic of its own: the two skills it runs already define every step, gate and format, and this file must never contradict them.

| Order | Skill | Touches | Gate |
|---|---|---|---|
| 1 | `docs-sync` (`.claude/skills/docs-sync/SKILL.md`) | `docs/backend/README.md`, `docs/backend/CLAUDE.md`, and the root `README.md`/`CLAUDE.md`/`STARTERS.md` only where its table says so | Lists the sections to change and waits for the user's yes before writing |
| 2 | `api-collection-sync` (`.claude/skills/api-collection-sync/SKILL.md`) | `bruno/`, `postman/collection.json` | None; regenerates from source |

| Request | What to run |
|---|---|
| "sync everything", "update docs and the collection", end of a backend change | 1 then 2 |
| "update the docs", "update readme", "sync CLAUDE.md" | `docs-sync` only |
| "sync the Bruno collection", "regenerate the Postman collection", "add the new endpoint to the collection" | `api-collection-sync` only |

## Notes

- Run docs-sync first: the endpoint tables in the docs and the collections are derived from the same controllers, and finishing the docs first means any controller or permission surprise is found once.
- Both read source files directly (controllers, `PermissionCatalog`, `appsettings*.json`, `*.csproj`); never edit them from here.
- Roadmap rule: features listed as "Coming soon" in the Delivery Roadmap stay that way until their phase ships. Do not document or add collection requests for them ahead of the phase; when a phase lands, update both docs and collections in the same change.
- If the backend contract changed and the client consumes it, finish here, then run the Core.Client `api-client-sync` skill (it reads this repo's controllers and compares them with `Core.Client/src/infrastructure/api/`).
- This sync edits files only. Committing is `git-chunk-commits` (explicit paths, Conventional Commits such as `docs:` / `docs(api):`, no AI attribution lines); pushing needs the owner's approval.
