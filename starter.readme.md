# Backend Starter

## Auth (JWT access token + rotating refresh token)

### Overview

- The API issues a short-lived JWT **access token** and a long-lived **refresh token**.
- The refresh token is **stored in the browser as an HttpOnly cookie** (not returned to JavaScript).
- When the access token expires, the client calls the refresh endpoint to obtain a new access token.
- Refresh tokens are **rotated**: each refresh request revokes the previous refresh token and issues a new one.

### Endpoints

- `POST /api/v1/auth/login`
  - **Response**: `{ "accessToken": "..." }`
  - **Side-effect**: sets `refresh_token` cookie (HttpOnly)

- `POST /api/v1/auth/refresh`
  - **Request body**: optional (refresh token can be provided in body, but cookie is preferred)
  - **Response**: `{ "accessToken": "..." }`
  - **Side-effect**: rotates and sets a new `refresh_token` cookie

- `POST /api/v1/auth/logout`
  - **Request body**: optional
  - **Response**: success envelope
  - **Side-effect**: revokes refresh token in DB and clears cookie

### Frontend: what to do

- Use the returned `accessToken` for API calls:
  - `Authorization: Bearer <accessToken>`

- On `401 Unauthorized` due to expiration:
  - call `POST /api/v1/auth/refresh`
  - retry the original request with the new `accessToken`

- Send cookies on refresh/logout calls:
  - `fetch(..., { credentials: 'include' })`
  - `axios` with `{ withCredentials: true }`

- Keep `accessToken` in memory if possible.
  - If you persist it, prefer short-lived storage and treat it as sensitive.

### Frontend: what to avoid

- Do **not** store refresh tokens in:
  - `localStorage`
  - `sessionStorage`
  - IndexedDB

- Avoid patterns that increase XSS risk:
  - rendering unsanitized HTML
  - `dangerouslySetInnerHTML` without sanitization

- Add a strict Content Security Policy (CSP) if you control the hosting layer.

### Security notes

- If an attacker steals a valid refresh token, they can refresh until it expires or is revoked.
- Using an **HttpOnly** cookie prevents JavaScript from reading the refresh token and reduces XSS-based theft.
- Rotation limits replay: once a refresh token is used, it is revoked and replaced.
