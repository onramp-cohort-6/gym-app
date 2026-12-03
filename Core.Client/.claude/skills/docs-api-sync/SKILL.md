---
name: docs-api-sync
description: Combined entry for the React client's end-of-change sync, scoped to Core.Client/ - runs the client docs-sync skill (Core.Client/README.md and CLAUDE.md) and the client api-client-sync skill (drift audit of src/infrastructure/api, endpoint.config and domain interfaces against the backend controllers in this repository), in that order. Use when asked to "sync everything" for the client, after backend endpoint changes land and the client must follow, or at the end of a client feature that adds a page or API function. A request naming only one ("update the client docs", "check the API client for drift") should call that single skill directly. Needs no running server. The backend docs and the Bruno/Postman collections are the repository-root docs-api-sync skill, not this one.
---

# docs-api-sync (Core.Client)

A thin combined entry. It holds no sync logic of its own: the two client skills define every step and gate, and this file must never contradict them. Run from `Core.Client/`.

| Order | Skill | Touches | Gate |
|---|---|---|---|
| 1 | `api-client-sync` (`Core.Client/.claude/skills/api-client-sync/SKILL.md`) | Report first; `src/infrastructure/api/`, `src/configs/endpoint.config.ts`, `src/domain/interfaces/` only after the user approves specific fixes | Fixes need explicit approval |
| 2 | `docs-sync` (`Core.Client/.claude/skills/docs-sync/SKILL.md`) | `Core.Client/README.md`, `Core.Client/CLAUDE.md` | Lists the sections to change and waits for the user's yes before writing |

Run api-client-sync first: fixing drift can add or rename API functions and endpoints, which the docs then describe.

| Request | What to run |
|---|---|
| "sync everything for the client", end of a client feature, after backend endpoint changes | 1 then 2 |
| "check the API client for drift", "did the contract change" | `api-client-sync` only |
| "update the client docs", "sync the client README" | `docs-sync` only |

## Notes

- If the backend itself changed (new endpoint, entity, permission), the root `docs-api-sync` skill (backend docs + Bruno/Postman) comes first; then this one.
- Features marked `comingSoon` in `src/configs/features.config.ts` stay documented as coming soon until their backend is real; do not document them as working, and do not wire an API call for them.
- Never edit `src/kit/` or `src/core/`. After applying approved API fixes run `npx tsc --noEmit -p tsconfig.json`, `npm run build` and `npm run lint` from `Core.Client/` (build-ops skill) and report the result.
- This sync edits files only. Committing is `git-chunk-commits` (explicit paths, Conventional Commits, no AI attribution lines); pushing needs the owner's approval.
