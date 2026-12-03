---
name: api-collection-sync
description: >
  Role: the standing bridge between this backend's controllers (Core.Api/Controllers) and everything
  the client team uses to talk to the API (the bruno/ and postman/ folders at the repo root). Creates and keeps Bruno (.bru files) and Postman (collection.json) API
  collections in sync with the actual codebase, so they are always a truthful, ready-to-import
  contract for frontend/API consumers — never a stale artifact someone has to hand-edit. Invoke
  this skill whenever the user asks to create, update, refresh, or sync a Bruno collection, a
  Postman collection, or an API client collection — or whenever endpoints have changed and the
  collection might be stale. It edits only files under bruno/ and postman/. For the React client's
  typed API functions use the api-client-sync skill under Core.Client/.claude/skills. Per Plan.md's standing rule, this should run at the end of every
  phase that adds/changes/removes an endpoint, alongside the `docs-sync` skill (which updates
  the docs/backend README.md/CLAUDE.md prose; docs-api-sync runs both) — the two together keep the human-facing docs and the
  machine-importable collections both current. Works by reading controllers and CQRS
  command/query records directly from source; does NOT require a running server. Also triggers
  when the user says things like "add the new endpoint to the collection", "regenerate the API
  collection", or "my collection is out of date".
---

# API Collection Sync

**Role in the workflow**: this skill is the mechanism that keeps the frontend-facing API contract
(Bruno + Postman) truthful. It has one job — read the controllers and CQRS records that are the
source of truth, and regenerate the collections to match. It does not touch prose documentation
(that's `docs-sync`'s job) and does not require a running server or a live API call — everything is
derived statically from source, so it can run in CI or immediately after any endpoint change.

Reads the project's controllers and CQRS command/query records to generate or update Bruno
collections and Postman collections. No running server needed — everything is derived from source.

**Repository facts to respect**
- Controllers: `Core.Api/Controllers/*.cs`, all under `/api/v1/`. Collections: `bruno/` (with `bruno/environments/local.bru`) and `postman/collection.json` at the repo root. Verify with Glob before writing; do not create a second collection folder.
- API base URL for new environments: `https://localhost:7125` (http `5121`). If an existing `local.bru` or the Postman `baseUrl` still says another port, the Postman file is regenerated in full so it gets corrected; `local.bru` is never overwritten, so tell the user to fix it by hand.
- The existing login request uses the Bruno variables `{{ad-email}}` (plain) and `{{ad-password}}` (secret) and only saves `accessToken` after login. Keep that style; only add `userId`/`workspaceId` setters when the response record really contains those fields.
- Never put a real password, key or token into a collection or environment file (root CLAUDE.md: no secrets in the repository). Use variables and the public seed placeholder only.
- A skill run edits collection files only. It does not commit: committing is git-chunk-commits (explicit paths), and the collection change should travel with the endpoint change it documents.

---

## Step 1 — Understand scope

Ask (or infer from context) which collection(s) to produce:
- **Bruno only** (user already using Bruno, no Postman)
- **Postman only**
- **Both**

If ambiguous, produce both — it costs nothing extra.

---

## Step 2 — Discover all endpoints

Glob for `**/*Controller.cs` (exclude test/sample projects). For each controller file, read it and extract:

| What | How to find it |
|---|---|
| Route prefix | `[Route("api/v1/[controller]")]` on the class, or literal string |
| HTTP method | `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpDelete]`, `[HttpPatch]` on each action |
| Route template | The string argument to the HTTP method attribute, e.g. `[HttpGet("{userId:guid}")]` |
| Auth requirement | `[Authorize]` on class (all protected) or action; `[Authorize(Policy = "...")]` for permission |
| Query params | `[FromQuery] Type name` parameters — note which are nullable/optional |
| Body param | Parameter with no attribute and not a route param — find its record type |
| Route params | Names inside `{...}` in the route template |
| Multipart | `[Consumes("multipart/form-data")]` or `IFormFile` parameter |

Build a flat list of endpoint descriptors:

```
{
  name: "Login",
  method: "POST",
  path: "/api/v1/auth/login",
  auth: "none",           // "none" | "bearer"
  permission: null,       // e.g. "users.read"
  bodyType: "LoginQuery", // null if no body
  queryParams: [],
  routeParams: [],
  isMultipart: false,
  isLogin: true,          // POST that returns an access token
  isRegister: false,      // POST that creates a user and may return a token
  isRefresh: false,       // POST that rotates the refresh token and returns a new access token
  isLogout: false,        // POST that revokes the refresh token
  folder: "auth"          // derived from controller name, lowercased
}
```

**Folder name**: strip `Controller` suffix, lowercase. `AuthController` → `auth`, `UsersController` → `users`.

**Detect auth operation flags** (check action name AND response shape):

| Flag | Match condition |
|---|---|
| `isLogin` | Action named `Login` (or `SignIn`) **and** returns `AccessToken` / sets a cookie |
| `isRegister` | Action named `Register` (or `SignUp`) — check if its handler/response also returns `AccessToken` |
| `isRefresh` | Action named `Refresh` (or `RefreshToken`) — rotates tokens |
| `isLogout` | Action named `Logout` (or `SignOut`) — clears cookie / revokes token |

When `isRegister` is true: read the command handler file to check if the response includes `AccessToken` — if so, set `registerReturnsToken: true`.

---

## Step 3 — Resolve request body shapes

For each endpoint with a `bodyType`, find the corresponding record file:

```
Glob: **/<BodyType>.cs
```

Read it and extract constructor parameters (for `record` types) or public properties. Build a JSON example object using these type mappings:

| C# type | JSON example |
|---|---|
| `string` | `"example"` |
| `string?` | `null` |
| `Guid` | `"{{variableName}}"` if it looks like an ID, else `"00000000-0000-0000-0000-000000000000"` |
| `Guid?` | `null` |
| `int` | `1` |
| `bool` | `true` |
| `List<string>` | `["item1", "item2"]` |
| `List<Guid>` | `["00000000-0000-0000-0000-000000000000"]` |
| `DateTimeOffset` | `"01012025 00:00:00"` (this API's `ddMMyyyy HH:mm:ss` UTC format, `DateTimeOffsetFormatConverter`) |
| `DateTimeOffset?` | `null` |
| enum | the number of a valid member (the API has no `JsonStringEnumConverter`, enums travel as numbers) |

Use realistic placeholders — `"newuser@example.com"` for `Email`, `"Example Name"` for `Name`/`DisplayName`, `"SecurePass@123"` for `Password`.

**Important**: strip fields that are injected from the route. If the command has `UserId` but the controller does `command with { UserId = userId }`, omit `UserId` from the body.

---

## Step 4 — Generate Bruno collection

### Directory layout

```
bruno/
  bruno.json
  environments/
    local.bru
  <folder>/
    <endpoint-slug>.bru
```

If `bruno/` already exists, update in place:
- Write/overwrite `.bru` files for all current endpoints
- Create new `.bru` files for new endpoints
- Remove `.bru` files whose endpoint no longer exists in any controller
- Leave `environments/local.bru` untouched (user may have filled in values)

### bruno.json

```json
{
  "version": "1",
  "name": "<Project Name>",
  "type": "collection",
  "ignore": ["node_modules", ".git"]
}
```

### environments/local.bru

Only write if it does NOT already exist:

```
vars {
  baseUrl: https://localhost:7125
  accessToken:
  userId:
  workspaceId:
  roleId:
}

vars:secret [
  accessToken
]
```

Add other ID-shaped vars that appear frequently as route params.

### .bru file format

```
meta {
  name: <Human Readable Name>
  type: http
  seq: <number>
}

<method-lowercase> {
  url: {{baseUrl}}<path>
  body: <json|none|multipartForm>
  auth: <bearer|none>
}

auth:bearer {
  token: {{accessToken}}
}

body:json {
  {
    "field": "value"
  }
}

params:query {
  ~optionalParam:
  requiredParam: defaultValue
}

script:post-response {
  ...
}
```

**Rules:**
- Only include `auth:bearer` block when `auth: bearer`
- Only include `body:json` block when there is a request body
- Only include `params:query` block when there are query params
- Prefix optional/nullable query params with `~` (disabled by default)
- Route params like `{userId:guid}` → `{{userId}}` in the URL (strip `:guid`, `:int` constraints)
- `seq` starts at 1 per folder; order: GET first, then POST, PUT, DELETE

### Auth post-response scripts (Bruno)

Apply exactly the scripts below based on the endpoint's auth flags. Do NOT add a `script:post-response` block to non-auth endpoints.

**Login** (`isLogin: true`):
```
script:post-response {
  if (res.status === 200) {
    const data = res.body.payload;
    bru.setEnvVar("accessToken", data.accessToken);

    if (data.userId) {
      bru.setEnvVar("userId", data.userId);
    }

    if (data.workspaceId) {
      bru.setEnvVar("workspaceId", data.workspaceId);
    }
  }
}
```

**Register** (`isRegister: true`, only when `registerReturnsToken: true`):
```
script:post-response {
  if (res.status === 200 || res.status === 201) {
    const data = res.body.payload;
    if (data && data.accessToken) {
      bru.setEnvVar("accessToken", data.accessToken);
    }

    if (data && data.userId) {
      bru.setEnvVar("userId", data.userId);
    }

    if (data && data.workspaceId) {
      bru.setEnvVar("workspaceId", data.workspaceId);
    }
  }
}
```

If `registerReturnsToken: false`, omit the register script entirely.

**Refresh** (`isRefresh: true`):
```
script:post-response {
  if (res.status === 200) {
    bru.setEnvVar("accessToken", res.body.payload.accessToken);
  }
}
```

**Logout** (`isLogout: true`):
```
script:post-response {
  if (res.status === 200) {
    bru.setEnvVar("accessToken", "");
    bru.setEnvVar("userId", "");
  }
}
```

**Multipart upload:**
```
body:multipartForm {
  file: @file()
}
```

**Permission comment** — add as first line of the file when the endpoint has a required permission:
```
# Requires: users.read
```

---

## Step 5 — Generate Postman collection

Always regenerate `postman/collection.json` in full — no partial update.

### Collection root (v2.1)

```json
{
  "info": {
    "name": "<Project Name>",
    "_postman_id": "<reuse existing UUID if file already existed, else generate new>",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "auth": {
    "type": "bearer",
    "bearer": [{ "key": "token", "value": "{{accessToken}}", "type": "string" }]
  },
  "variable": [
    { "key": "baseUrl", "value": "https://localhost:7125" },
    { "key": "accessToken", "value": "" },
    { "key": "userId", "value": "" },
    { "key": "workspaceId", "value": "" },
    { "key": "roleId", "value": "" }
  ],
  "item": [ ...folders ]
}
```

### Request item

```json
{
  "name": "Login",
  "description": "Requires permission: users.read",
  "request": {
    "method": "POST",
    "auth": { "type": "noauth" },
    "header": [{ "key": "Content-Type", "value": "application/json" }],
    "url": {
      "raw": "{{baseUrl}}/api/v1/auth/login",
      "host": ["{{baseUrl}}"],
      "path": ["api", "v1", "auth", "login"],
      "query": []
    },
    "body": {
      "mode": "raw",
      "raw": "{\n  \"email\": \"admin@example.com\",\n  \"password\": \"Admin@1234\"\n}",
      "options": { "raw": { "language": "json" } }
    }
  },
  "event": [{
    "listen": "test",
    "script": {
      "type": "text/javascript",
      "exec": [
        "if (pm.response.code === 200) {",
        "  const data = pm.response.json().payload;",
        "  pm.collectionVariables.set('accessToken', data.accessToken);",
        "  if (data.userId) pm.collectionVariables.set('userId', data.userId);",
        "  if (data.workspaceId) pm.collectionVariables.set('workspaceId', data.workspaceId);",
        "}"
      ]
    }
  }]
}
```

### Auth event scripts (Postman)

Apply exactly the `event` arrays below based on the endpoint's auth flags. Non-auth endpoints get no `event` array.

**Login** (`isLogin: true`):
```json
"event": [{
  "listen": "test",
  "script": {
    "type": "text/javascript",
    "exec": [
      "if (pm.response.code === 200) {",
      "  const data = pm.response.json().payload;",
      "  pm.collectionVariables.set('accessToken', data.accessToken);",
      "  if (data.userId) pm.collectionVariables.set('userId', data.userId);",
      "  if (data.workspaceId) pm.collectionVariables.set('workspaceId', data.workspaceId);",
      "}"
    ]
  }
}]
```

**Register** (`isRegister: true`, only when `registerReturnsToken: true`):
```json
"event": [{
  "listen": "test",
  "script": {
    "type": "text/javascript",
    "exec": [
      "const code = pm.response.code;",
      "if (code === 200 || code === 201) {",
      "  const data = pm.response.json().payload;",
      "  if (data && data.accessToken) pm.collectionVariables.set('accessToken', data.accessToken);",
      "  if (data && data.userId) pm.collectionVariables.set('userId', data.userId);",
      "  if (data && data.workspaceId) pm.collectionVariables.set('workspaceId', data.workspaceId);",
      "}"
    ]
  }
}]
```

**Refresh** (`isRefresh: true`):
```json
"event": [{
  "listen": "test",
  "script": {
    "type": "text/javascript",
    "exec": [
      "if (pm.response.code === 200) {",
      "  pm.collectionVariables.set('accessToken', pm.response.json().payload.accessToken);",
      "}"
    ]
  }
}]
```

**Logout** (`isLogout: true`):
```json
"event": [{
  "listen": "test",
  "script": {
    "type": "text/javascript",
    "exec": [
      "if (pm.response.code === 200) {",
      "  pm.collectionVariables.set('accessToken', '');",
      "  pm.collectionVariables.set('userId', '');",
      "}"
    ]
  }
}]
```

**Auth rules:**
- Public endpoints: `"auth": { "type": "noauth" }`
- Protected endpoints: omit `auth` entirely (inherits collection-level bearer)

**URL:** split path on `/`, filter empty strings → `path` array.

**Query params:** `{ "key": "page", "value": "1", "disabled": false }` for required; `"disabled": true` for optional.

**Multipart:**
```json
"body": {
  "mode": "formdata",
  "formdata": [{ "key": "file", "type": "file", "src": "" }]
}
```

---

## Step 6 — Announce what changed

```
Bruno collection — bruno/
  + created: auth/login.bru, users/create-user.bru
  ~ updated: users/get-users.bru (new query param added)
  - removed: users/old-endpoint.bru

Postman collection — postman/collection.json
  Regenerated (24 requests across 6 folders)

Notes:
  • Fill in {{userId}}, {{workspaceId}}, {{roleId}} in the local environment before using parameterised requests.
  • Run Login first — it auto-saves {{accessToken}} via the post-response script.
  • Unresolved bodies: none
```

List any endpoints whose body record file couldn't be found under "Unresolved" so the user can fill them in manually.
