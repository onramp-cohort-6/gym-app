# Real-API Integration + Profile Feature Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Wire the frontend to the real ASP.NET backend at `D:\Work\Projects\dotnet-backend-starter`, fixing the API client envelope, auth flow, and endpoint paths, then add a Profile page for the `me` endpoints (change password, change email, avatar).

**Architecture:** The backend wraps every response in `{ status, message, errors, payload }`. `ApiClient.extractData` currently checks for `.data` and `.result` but not `.payload`, so every real API call returns the whole envelope instead of the inner data — that is the critical blocker. Auth is also completely different: the backend uses `/auth/login`, `/auth/register`, `/auth/logout`, `/auth/refresh` and login returns only `{ accessToken }` (refresh token is in an httpOnly cookie). A new Profile feature page implements the `/users/me/change-password`, `/users/me/email`, and `/users/me/avatar` endpoints following the same `index.tsx / hooks/ / sections/ / interfaces/` pattern used throughout the app.

**Tech Stack:** React 19, TypeScript 5.7, Vite 7, Zustand, React Hook Form, Zod 4, Tailwind CSS 4, `@/core` ApiClient, ASP.NET backend (api/v1 prefix, camelCase JSON)

## Global Constraints

- All HTTP calls via `apiClient` from `@/core`, wrapped with `handleResponse<ApiResponse<T>>(raw)`. No `fetch` or Axios in components or hooks.
- HTTP functions go in `src/infrastructure/api/` only. One file per domain.
- Never use `any`. Export every component's props interface from its own `interfaces/index.ts`.
- Feature pages follow `index.tsx / hooks/ / sections/ / interfaces/` pattern. `index.tsx` composes sections only — no state or API calls. Hook owns all state and actions. Sections are purely presentational (receive props only).
- Do not restructure `src/core/` or `src/kit/`.
- `@/` maps to `src/`. No relative `../` imports across feature boundaries.

---

## Backend Contract Reference

**Response envelope** (all endpoints):
```json
{ "status": true, "message": "...", "errors": null, "payload": <T> }
```
Error response: `{ "status": false, "message": "...", "errors": { "field": ["msg"] } }`

**Auth endpoints** (no auth header required):
| Method | Path | Request body | Payload |
|--------|------|-------------|---------|
| POST | `/auth/login` | `{ email, password }` | `{ accessToken: string }` + httpOnly cookie `refresh_token` |
| POST | `/auth/register` | `{ email, password, displayName? }` | `string` (userId Guid) |
| POST | `/auth/logout` | `{}` (reads cookie) | void |
| POST | `/auth/refresh` | `{}` (reads cookie) | `{ accessToken: string }` + new cookie |

**Users `/users/me/...`** (requires Bearer token):
| Method | Path | Request body | Payload |
|--------|------|-------------|---------|
| POST | `/users/me/change-password` | `{ currentPassword, newPassword }` | void |
| PUT | `/users/me/email` | `{ newEmail, password }` | void |
| POST | `/users/me/avatar` | `multipart/form-data` file field `file` | `string` (avatar URL) |
| DELETE | `/users/me/avatar` | — | void |

**All other endpoints** (Users, Roles, Permissions, Tenants, Activity) paths are unchanged from the mock — only the base URL changes. The IDs are GUIDs serialized as strings (already compatible with TypeScript `string` type).

---

## File Map

**Modified (infrastructure):**
- `src/infrastructure/http/client/ApiClient/index.ts` — add `payload` to `extractData`
- `src/infrastructure/http/client/MockApiClient/index.ts` — update auth paths + add profile handlers
- `src/infrastructure/api/AuthService.ts` — complete rewrite for new auth contract
- `src/configs/endpoint.config.ts` — new auth paths, new profile paths
- `src/configs/app.config.ts` — `enableMock: false` in Task 13 only

**Modified (domain / types):**
- `src/@types/auth.ts` — update `SignInResponse`, remove `SignUpResponse`, add `RefreshResponse`
- `src/domain/interfaces/IUser.ts` — `isActive: boolean | null`, `isDeleted: boolean | null`

**Modified (auth):**
- `src/auth/AuthProvider.tsx` — consume new login response, decode JWT for user info, register → auto-login

**Created (utilities / infrastructure):**
- `src/utils/decodeJwt.ts` — base64url JWT payload decoder, `extractUserFromJwt`
- `src/infrastructure/api/profileApi.ts` — `apiChangePassword`, `apiChangeEmail`, `apiUploadMyAvatar`, `apiDeleteMyAvatar`

**Created (feature):**
- `src/features/profile/index.tsx`
- `src/features/profile/hooks/index.ts`
- `src/features/profile/interfaces/index.ts`
- `src/features/profile/sections/AvatarSection/index.tsx`
- `src/features/profile/sections/ChangeEmailSection/index.tsx`
- `src/features/profile/sections/ChangePasswordSection/index.tsx`

**Modified (routing / nav):**
- `src/configs/routes.config/routes.config.ts` — add profile route
- `src/kit/configs/navigation.config/index.ts` — add profile nav entry
- `src/kit/configs/navigation-icon.config.tsx` — add profile icon
- `src/locales/lang/en.json` — add `nav.profile`

---

## Task 1: Fix `ApiClient.extractData` — the `payload` envelope

**This is the critical blocker.** The backend wraps all data in `{ ..., "payload": T }`. `extractData` currently returns the entire envelope object as `T`, so every real API call returns wrong data. Must be fixed before anything else.

**Files:**
- Modify: `src/infrastructure/http/client/ApiClient/index.ts`

**Produces:** `extractData` that checks `payload` → `data` → `result` → body fallback.

- [ ] **Step 1: Update `extractData` in `ApiClient/index.ts`**

Replace the `extractData` method (currently lines 73–82):

```typescript
private extractData<T>(body: unknown): T | null {
    if (body === null || body === undefined) return null
    if (typeof body === 'object' && body !== null) {
        if ('payload' in body)
            return (body as Record<string, unknown>)['payload'] as T
        if ('data' in body)
            return (body as Record<string, unknown>)['data'] as T
        if ('result' in body)
            return (body as Record<string, unknown>)['result'] as T
    }
    return body as T
}
```

- [ ] **Step 2: Verify build passes**

```powershell
cd D:\Work\Projects\react-admin-starter
npm run build
```

Expected: build succeeds with no TypeScript errors.

- [ ] **Step 3: Commit**

```powershell
git add src/infrastructure/http/client/ApiClient/index.ts
git commit -m "fix: ApiClient.extractData handles backend payload envelope"
```

---

## Task 2: Update `IUser` — nullable `isActive` / `isDeleted`

The backend's `UserResponse` declares `bool? IsActive` and `bool? IsDeleted` — callers without admin visibility receive `null` for those fields. The frontend's `IUser` currently types them as `boolean`, which will cause runtime mismatches.

**Files:**
- Modify: `src/domain/interfaces/IUser.ts`

**Produces:** `IUser.isActive: boolean | null`, `IUser.isDeleted: boolean | null`.

- [ ] **Step 1: Update `src/domain/interfaces/IUser.ts`**

Replace the file entirely:

```typescript
export default interface IUser {
    id: string
    email: string
    displayName: string | null
    roleId: string
    roleLevel: number
    tenantId: string | null
    isActive: boolean | null
    isDeleted: boolean | null
    avatarUrl?: string | null
}
```

- [ ] **Step 2: Fix downstream TS errors from nullable fields**

```powershell
npm run build
```

If the build reports errors in section components that compare `isActive`/`isDeleted`, update those comparisons to handle `null`:

```typescript
// Before
{user.isActive ? 'Active' : 'Inactive'}

// After — null renders an em-dash
{user.isActive === null ? '—' : user.isActive ? 'Active' : 'Inactive'}
```

Similarly for `isDeleted`:
```typescript
// Before
{user.isDeleted && <Badge>Deleted</Badge>}

// After
{user.isDeleted === true && <Badge>Deleted</Badge>}
```

- [ ] **Step 3: Commit**

```powershell
git add src/domain/interfaces/IUser.ts
git commit -m "fix: IUser.isActive and isDeleted are nullable per backend visibility rules"
```

---

## Task 3: Rewrite `endpoint.config.ts`

All auth paths change. New profile paths are added. The base prefix (`/api/v1`) is handled by `VITE_API_BASE_URL` — paths here are relative to that base.

**Files:**
- Modify: `src/configs/endpoint.config.ts`

**Produces:** All endpoint paths aligned to the backend's `api/v1/[controller]` routing.

- [ ] **Step 1: Replace `src/configs/endpoint.config.ts`**

```typescript
export const apiPrefix = '/api/v1'

const endpointConfig = {
    // Auth
    login:           '/auth/login',
    register:        '/auth/register',
    logout:          '/auth/logout',
    refresh:         '/auth/refresh',

    // Users
    users:                '/users',
    userById:             (id: string) => `/users/${id}`,
    userResetPassword:    (id: string) => `/users/${id}/reset-password`,

    // Profile (me)
    myChangePassword: '/users/me/change-password',
    myEmail:          '/users/me/email',
    myAvatar:         '/users/me/avatar',
    userAvatar:       (id: string) => `/users/${id}/avatar`,

    // Roles
    roles:            '/roles',
    roleById:         (id: string) => `/roles/${id}`,
    assignableRoles:  '/roles/assignable',
    rolePermissions:  (id: string) => `/roles/${id}/permissions`,

    // Permissions
    permissions:   '/permissions',
    myPermissions: '/permissions/mine',

    // Tenants
    tenants:        '/tenants',
    tenantChildren: (id: string) => `/tenants/${id}/children`,

    // Activity Log
    activity:       '/activity',
    userActivity:   (userId: string) => `/activity/users/${userId}`,
    entityActivity: (type: string, id: string) => `/activity/entities/${type}/${id}`,
}

export default endpointConfig
```

- [ ] **Step 2: Verify build**

```powershell
npm run build
```

Expect errors in `AuthService.ts` (references to removed keys `signIn`, `signUp`, `signOut`) — those are fixed in Task 6. All other files should be clean.

- [ ] **Step 3: Commit**

```powershell
git add src/configs/endpoint.config.ts
git commit -m "fix: endpoint paths aligned to backend api/v1 routing"
```

---

## Task 4: Update `@types/auth.ts`

Login returns `{ accessToken }` only — no user object. Register returns a GUID string. Remove `SignUpResponse` (it no longer exists). Add `RefreshResponse`.

**Files:**
- Modify: `src/@types/auth.ts`

**Produces:** `SignInResponse = { accessToken: string }`, `RefreshResponse = { accessToken: string }`, `SignUpCredential` without `userName`.

- [ ] **Step 1: Replace `src/@types/auth.ts`**

```typescript
export type SignInCredential = {
    email: string
    password: string
}

export type SignInResponse = {
    accessToken: string
}

export type SignUpCredential = {
    email: string
    password: string
    displayName?: string
}

export type RefreshResponse = {
    accessToken: string
}

export type ForgotPassword = {
    email: string
}

export type ResetPassword = {
    password: string
}

export type AuthRequestStatus = 'success' | 'failed' | ''

export type AuthResult = Promise<{
    status: AuthRequestStatus
    message: string
}>

export type User = {
    userId?: string | null
    avatar?: string | null
    userName?: string | null
    email?: string | null
    authority?: string[]
}

export type Token = {
    accessToken: string
    refreshToken?: string
}

export type OauthSignInCallbackPayload = {
    onSignIn: (tokens: Token, user?: User) => void
    redirect: () => void
}
```

- [ ] **Step 2: Fix the SignUp form field name**

Open `src/features/auth/SignUp/components/SignUpForm.tsx`. If it has a `userName` field in the form, rename it to `displayName` (or keep `userName` in the form but map it in `AuthProvider` — see Task 7 Step 2). The `SignUpCredential` type now uses `displayName?` instead of `userName`.

- [ ] **Step 3: Verify build**

```powershell
npm run build
```

Expect errors in `AuthService.ts` — fixed in Task 6.

- [ ] **Step 4: Commit**

```powershell
git add src/@types/auth.ts src/features/auth/SignUp/components/SignUpForm.tsx
git commit -m "fix: auth types aligned to backend login response (accessToken only, no user)"
```

---

## Task 5: Create `src/utils/decodeJwt.ts`

After login the backend returns only `accessToken`. User info (userId, email, displayName, roles) lives inside the JWT claims. This utility decodes the token payload (base64url) without signature verification — verification happens on the backend with every request.

**Files:**
- Create: `src/utils/decodeJwt.ts`

**Produces:** `decodeJwt(token): JwtClaims`, `extractUserFromJwt(token)` returning `{ userId, email, userName, authority }`.

ASP.NET Identity default claim names: `sub` → userId, `email` → email, `name` or `unique_name` → displayName, `role` → single string or string[].

- [ ] **Step 1: Create `src/utils/decodeJwt.ts`**

```typescript
export interface JwtClaims {
    sub?: string
    email?: string
    name?: string
    unique_name?: string
    role?: string | string[]
    [key: string]: unknown
}

export function decodeJwt(token: string): JwtClaims {
    try {
        const parts = token.split('.')
        if (parts.length !== 3) return {}
        const payload = parts[1]
        const padded = payload + '='.repeat((4 - (payload.length % 4)) % 4)
        const decoded = atob(padded.replace(/-/g, '+').replace(/_/g, '/'))
        return JSON.parse(decoded) as JwtClaims
    } catch {
        return {}
    }
}

export function extractUserFromJwt(token: string): {
    userId: string | null
    email: string | null
    userName: string | null
    authority: string[]
} {
    const claims = decodeJwt(token)
    const role = claims.role
    const authority = Array.isArray(role)
        ? role
        : typeof role === 'string'
          ? [role]
          : []

    return {
        userId: claims.sub ?? null,
        email: claims.email ?? null,
        userName: claims.name ?? claims.unique_name ?? claims.email ?? null,
        authority,
    }
}
```

- [ ] **Step 2: Verify build**

```powershell
npm run build
```

Expected: no errors.

- [ ] **Step 3: Commit**

```powershell
git add src/utils/decodeJwt.ts
git commit -m "feat: JWT decoder utility — extract user info from access token claims"
```

---

## Task 6: Rewrite `AuthService.ts`

Replace all four functions with the new backend contract. Remove the mock fallback in `apiLogin` (it was a workaround in the old file; the `MockApiClient` handles mock mode natively).

**Files:**
- Modify: `src/infrastructure/api/AuthService.ts`

**Consumes:** `endpointConfig.login`, `.register`, `.logout`, `.refresh` (Task 3). `SignInCredential`, `SignUpCredential`, `SignInResponse`, `RefreshResponse` (Task 4).

**Produces:** `apiLogin`, `apiRegister`, `apiLogout`, `apiRefresh` — all importable by `AuthProvider`.

- [ ] **Step 1: Replace `src/infrastructure/api/AuthService.ts`**

```typescript
import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type {
    SignInCredential,
    SignUpCredential,
    SignInResponse,
    RefreshResponse,
} from '@/@types/auth'

export async function apiLogin(data: SignInCredential) {
    const raw = await apiClient.post<SignInResponse>(endpointConfig.login, data)
    return handleResponse<ApiResponse<SignInResponse>>(raw)
}

export async function apiRegister(data: SignUpCredential) {
    const raw = await apiClient.post<string>(endpointConfig.register, data)
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiLogout() {
    const raw = await apiClient.post<void>(endpointConfig.logout, {})
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiRefresh() {
    const raw = await apiClient.post<RefreshResponse>(endpointConfig.refresh, {})
    return handleResponse<ApiResponse<RefreshResponse>>(raw)
}
```

- [ ] **Step 2: Verify build**

```powershell
npm run build
```

Expect errors in `AuthProvider.tsx` (still imports `apiSignIn` etc.) — fixed in Task 7.

- [ ] **Step 3: Commit**

```powershell
git add src/infrastructure/api/AuthService.ts
git commit -m "fix: AuthService rewritten for backend auth contract"
```

---

## Task 7: Update `AuthProvider.tsx`

Login uses `apiLogin`, decodes the JWT for user info. Register calls `apiRegister` then `apiLogin` (backend returns only a userId from register). Sign-out calls `apiLogout`.

**Files:**
- Modify: `src/auth/AuthProvider.tsx`

**Consumes:** `apiLogin`, `apiRegister`, `apiLogout` (Task 6). `extractUserFromJwt` (Task 5). `SignInCredential`, `SignUpCredential` (Task 4).

- [ ] **Step 1: Replace `src/auth/AuthProvider.tsx`**

```typescript
import { useRef, useImperativeHandle, useState, useCallback } from 'react'
import AuthContext from './AuthContext'
import appConfig from '@/configs/app.config'
import { useSessionUser, useToken } from '@/store/authStore'
import { apiLogin, apiLogout, apiRegister } from '@/infrastructure/api/AuthService'
import { REDIRECT_URL_KEY } from '@/domain/constants/app.constant'
import { useNavigate } from 'react-router'
import { tokenProvider, UnauthorizedError } from '@/core'
import { extractUserFromJwt } from '@/utils/decodeJwt'
import type {
    SignInCredential,
    SignUpCredential,
    AuthResult,
    OauthSignInCallbackPayload,
    User,
    Token,
} from '@/@types/auth'
import type { ReactNode, Ref } from 'react'
import type { NavigateFunction } from 'react-router'

type AuthProviderProps = { children: ReactNode }

export type IsolatedNavigatorRef = {
    navigate: NavigateFunction
}

const IsolatedNavigator = ({ ref }: { ref: Ref<IsolatedNavigatorRef> }) => {
    const navigate = useNavigate()

    useImperativeHandle(ref, () => ({ navigate }), [navigate])

    return <></>
}

function AuthProvider({ children }: AuthProviderProps) {
    const signedIn = useSessionUser((state) => state.session.signedIn)
    const user = useSessionUser((state) => state.user)
    const setUser = useSessionUser((state) => state.setUser)
    const setSessionSignedIn = useSessionUser((state) => state.setSessionSignedIn)
    const { token, setToken } = useToken()
    const [tokenState, setTokenState] = useState(token)

    const authenticated = Boolean(tokenState && signedIn)

    const navigatorRef = useRef<IsolatedNavigatorRef>(null)

    const redirect = () => {
        const search = window.location.search
        const params = new URLSearchParams(search)
        const redirectUrl = params.get(REDIRECT_URL_KEY)
        navigatorRef.current?.navigate(
            redirectUrl ? redirectUrl : appConfig.authenticatedEntryPath,
        )
    }

    const handleSignIn = useCallback(
        (tokens: Token, userOverride?: User) => {
            tokenProvider.setToken(tokens.accessToken)
            setToken(tokens.accessToken)
            setTokenState(tokens.accessToken)
            setSessionSignedIn(true)

            if (userOverride) {
                setUser(userOverride)
            } else {
                const extracted = extractUserFromJwt(tokens.accessToken)
                setUser({
                    userId: extracted.userId,
                    email: extracted.email,
                    userName: extracted.userName,
                    authority: extracted.authority,
                    avatar: null,
                })
            }
        },
        [setToken, setSessionSignedIn, setUser],
    )

    const handleSignOut = useCallback(() => {
        tokenProvider.clearToken()
        setToken('')
        setUser({})
        setSessionSignedIn(false)
    }, [setToken, setUser, setSessionSignedIn])

    const signIn = async (values: SignInCredential): AuthResult => {
        try {
            const resp = await apiLogin(values)
            if (resp?.data) {
                handleSignIn({ accessToken: resp.data.accessToken })
                redirect()
                return { status: 'success', message: '' }
            }
            return { status: 'failed', message: 'Unable to sign in' }
        } catch (errors: unknown) {
            if (errors instanceof UnauthorizedError) handleSignOut()
            const e = errors as { message?: string }
            return {
                status: 'failed',
                message: e?.message ?? String(errors) ?? 'Unable to sign in',
            }
        }
    }

    // Backend register returns a userId Guid, not a token.
    // Auto-login immediately after to obtain the access token.
    const signUp = async (values: SignUpCredential): AuthResult => {
        try {
            await apiRegister({
                email: values.email,
                password: values.password,
                displayName: (values as SignUpCredential & { userName?: string }).userName
                    ?? values.displayName,
            })
            const loginResp = await apiLogin({
                email: values.email,
                password: values.password,
            })
            if (loginResp?.data) {
                handleSignIn({ accessToken: loginResp.data.accessToken })
                redirect()
                return { status: 'success', message: '' }
            }
            return {
                status: 'failed',
                message: 'Registration succeeded but login failed',
            }
        } catch (errors: unknown) {
            if (errors instanceof UnauthorizedError) handleSignOut()
            const e = errors as { message?: string }
            return {
                status: 'failed',
                message: e?.message ?? String(errors) ?? 'Unable to sign up',
            }
        }
    }

    const signOut = async () => {
        try {
            await apiLogout()
        } finally {
            handleSignOut()
            navigatorRef.current?.navigate('/')
        }
    }

    const oAuthSignIn = (callback: (payload: OauthSignInCallbackPayload) => void) => {
        callback({ onSignIn: handleSignIn, redirect })
    }

    return (
        <AuthContext.Provider
            value={{ authenticated, user, signIn, signUp, signOut, oAuthSignIn }}
        >
            {children}
            <IsolatedNavigator ref={navigatorRef} />
        </AuthContext.Provider>
    )
}

export default AuthProvider
```

- [ ] **Step 2: Verify build**

```powershell
npm run build
```

Expected: no TypeScript errors.

- [ ] **Step 3: Commit**

```powershell
git add src/auth/AuthProvider.tsx
git commit -m "fix: AuthProvider uses new login/register flow and decodes JWT for user info"
```

---

## Task 8: Create `src/infrastructure/api/profileApi.ts`

Thin API layer for the profile `me` endpoints. Avatar endpoints (`/users/me/avatar`) already exist in `userApi.ts` — they are duplicated here so the Profile feature has a single import.

**Files:**
- Create: `src/infrastructure/api/profileApi.ts`

**Consumes:** `endpointConfig.myChangePassword`, `.myEmail`, `.myAvatar` (Task 3).

**Produces:** `apiChangePassword`, `apiChangeEmail`, `apiUploadMyAvatar`, `apiDeleteMyAvatar` — consumed by the Profile hook (Task 9).

- [ ] **Step 1: Create `src/infrastructure/api/profileApi.ts`**

```typescript
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'

export interface ChangePasswordDto {
    currentPassword: string
    newPassword: string
}

export interface ChangeEmailDto {
    newEmail: string
    password: string
}

export async function apiChangePassword(data: ChangePasswordDto) {
    const raw = await apiClient.post<void>(endpointConfig.myChangePassword, data)
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiChangeEmail(data: ChangeEmailDto) {
    const raw = await apiClient.put<void>(endpointConfig.myEmail, data)
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiUploadMyAvatar(file: File) {
    const form = new FormData()
    form.append('file', file)
    const raw = await apiClient.sendFormData<string>('POST', endpointConfig.myAvatar, form)
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiDeleteMyAvatar() {
    const raw = await apiClient.del<void>(endpointConfig.myAvatar)
    return handleResponse<ApiResponse<void>>(raw)
}
```

- [ ] **Step 2: Verify build**

```powershell
npm run build
```

Expected: no errors.

- [ ] **Step 3: Commit**

```powershell
git add src/infrastructure/api/profileApi.ts
git commit -m "feat: profileApi — changePassword, changeEmail, avatar upload/delete"
```

---

## Task 9: Profile feature — interfaces, hook, page shell

**Files:**
- Create: `src/features/profile/interfaces/index.ts`
- Create: `src/features/profile/hooks/index.ts`
- Create: `src/features/profile/index.tsx`

**Consumes:** `apiChangePassword`, `apiChangeEmail`, `apiUploadMyAvatar`, `apiDeleteMyAvatar` (Task 8). `useSessionUser` from authStore.

**Produces:** `ProfileState`, `useProfileState`, `Profile` page — consumed by sections (Task 10) and router (Task 11).

- [ ] **Step 1: Create `src/features/profile/interfaces/index.ts`**

```typescript
export interface ChangePasswordFormValues {
    currentPassword: string
    newPassword: string
    confirmPassword: string
}

export interface ChangeEmailFormValues {
    newEmail: string
    password: string
}

export interface ProfileState {
    avatarUrl: string | null
    currentEmail: string | null
    loading: boolean
    changePassword: (data: ChangePasswordFormValues) => Promise<void>
    changeEmail: (data: ChangeEmailFormValues) => Promise<void>
    uploadAvatar: (file: File) => Promise<void>
    deleteAvatar: () => Promise<void>
}

export interface ChangePasswordSectionProps {
    onSubmit: (data: ChangePasswordFormValues) => Promise<void>
}

export interface ChangeEmailSectionProps {
    currentEmail: string | null
    onSubmit: (data: ChangeEmailFormValues) => Promise<void>
}

export interface AvatarSectionProps {
    avatarUrl: string | null
    loading: boolean
    onUpload: (file: File) => Promise<void>
    onDelete: () => Promise<void>
}
```

- [ ] **Step 2: Create `src/features/profile/hooks/index.ts`**

```typescript
import { useState, useCallback } from 'react'
import { useSessionUser } from '@/store/authStore'
import {
    apiChangePassword,
    apiChangeEmail,
    apiUploadMyAvatar,
    apiDeleteMyAvatar,
} from '@/infrastructure/api/profileApi'
import type {
    ProfileState,
    ChangePasswordFormValues,
    ChangeEmailFormValues,
} from '../interfaces'

export default function useProfileState(): ProfileState {
    const user = useSessionUser((state) => state.user)
    const setUser = useSessionUser((state) => state.setUser)
    const [loading, setLoading] = useState(false)

    const changePassword = useCallback(async (data: ChangePasswordFormValues) => {
        await apiChangePassword({
            currentPassword: data.currentPassword,
            newPassword: data.newPassword,
        })
    }, [])

    const changeEmail = useCallback(
        async (data: ChangeEmailFormValues) => {
            await apiChangeEmail({ newEmail: data.newEmail, password: data.password })
            setUser({ ...user, email: data.newEmail })
        },
        [user, setUser],
    )

    const uploadAvatar = useCallback(
        async (file: File) => {
            setLoading(true)
            try {
                const res = await apiUploadMyAvatar(file)
                if (res.data) {
                    setUser({ ...user, avatar: res.data })
                }
            } finally {
                setLoading(false)
            }
        },
        [user, setUser],
    )

    const deleteAvatar = useCallback(async () => {
        setLoading(true)
        try {
            await apiDeleteMyAvatar()
            setUser({ ...user, avatar: null })
        } finally {
            setLoading(false)
        }
    }, [user, setUser])

    return {
        avatarUrl: user.avatar ?? null,
        currentEmail: user.email ?? null,
        loading,
        changePassword,
        changeEmail,
        uploadAvatar,
        deleteAvatar,
    }
}
```

- [ ] **Step 3: Create `src/features/profile/index.tsx`**

```typescript
import useProfileState from './hooks'
import AvatarSection from './sections/AvatarSection'
import ChangeEmailSection from './sections/ChangeEmailSection'
import ChangePasswordSection from './sections/ChangePasswordSection'

const Profile = () => {
    const state = useProfileState()

    return (
        <div className="p-6 max-w-2xl mx-auto space-y-6">
            <h2 className="text-2xl font-semibold">Profile Settings</h2>

            <AvatarSection
                avatarUrl={state.avatarUrl}
                loading={state.loading}
                onUpload={state.uploadAvatar}
                onDelete={state.deleteAvatar}
            />

            <ChangeEmailSection
                currentEmail={state.currentEmail}
                onSubmit={state.changeEmail}
            />

            <ChangePasswordSection
                onSubmit={state.changePassword}
            />
        </div>
    )
}

export default Profile
```

- [ ] **Step 4: Verify build** (will error until sections exist — continue to Task 10)

```powershell
npm run build
```

- [ ] **Step 5: Commit**

```powershell
git add src/features/profile/interfaces/index.ts src/features/profile/hooks/index.ts src/features/profile/index.tsx
git commit -m "feat: Profile feature — interfaces, hook, page shell"
```

---

## Task 10: Profile feature — sections

Three presentational components. Each uses React Hook Form + Zod for validation. Sections receive only props — no direct API calls inside.

**Files:**
- Create: `src/features/profile/sections/AvatarSection/index.tsx`
- Create: `src/features/profile/sections/ChangeEmailSection/index.tsx`
- Create: `src/features/profile/sections/ChangePasswordSection/index.tsx`

**Consumes:** `AvatarSectionProps`, `ChangeEmailSectionProps`, `ChangePasswordSectionProps` (Task 9 interfaces).

- [ ] **Step 1: Create `src/features/profile/sections/AvatarSection/index.tsx`**

```typescript
import { useRef, useState } from 'react'
import type { AvatarSectionProps } from '../../interfaces'

const AvatarSection = ({ avatarUrl, loading, onUpload, onDelete }: AvatarSectionProps) => {
    const inputRef = useRef<HTMLInputElement>(null)
    const [error, setError] = useState<string | null>(null)

    const handleFileChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
        const file = e.target.files?.[0]
        if (!file) return
        if (!file.type.startsWith('image/')) {
            setError('Only image files are allowed')
            return
        }
        setError(null)
        try {
            await onUpload(file)
        } catch {
            setError('Upload failed. Please try again.')
        }
    }

    const handleDelete = async () => {
        setError(null)
        try {
            await onDelete()
        } catch {
            setError('Could not remove photo.')
        }
    }

    return (
        <div className="flex items-center gap-6 p-4 border border-gray-200 rounded-xl">
            <div className="w-20 h-20 rounded-full overflow-hidden bg-gray-100 flex items-center justify-center text-gray-400 text-3xl shrink-0">
                {avatarUrl ? (
                    <img src={avatarUrl} alt="Profile photo" className="w-full h-full object-cover" />
                ) : (
                    <span>?</span>
                )}
            </div>
            <div className="space-y-2">
                <p className="font-medium">Profile Photo</p>
                {error && <p className="text-red-500 text-sm">{error}</p>}
                <div className="flex gap-2">
                    <button
                        type="button"
                        disabled={loading}
                        onClick={() => inputRef.current?.click()}
                        className="px-3 py-1.5 text-sm border border-gray-300 rounded-lg hover:bg-gray-50 disabled:opacity-50"
                    >
                        {avatarUrl ? 'Change photo' : 'Upload photo'}
                    </button>
                    {avatarUrl && (
                        <button
                            type="button"
                            disabled={loading}
                            onClick={handleDelete}
                            className="px-3 py-1.5 text-sm text-red-600 border border-red-200 rounded-lg hover:bg-red-50 disabled:opacity-50"
                        >
                            Remove
                        </button>
                    )}
                </div>
                <input
                    ref={inputRef}
                    type="file"
                    accept="image/*"
                    className="hidden"
                    onChange={handleFileChange}
                />
            </div>
        </div>
    )
}

export default AvatarSection
```

- [ ] **Step 2: Create `src/features/profile/sections/ChangeEmailSection/index.tsx`**

```typescript
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useState } from 'react'
import type { ChangeEmailSectionProps, ChangeEmailFormValues } from '../../interfaces'

const schema = z.object({
    newEmail: z.string().email('Enter a valid email address'),
    password: z.string().min(1, 'Password is required'),
})

const ChangeEmailSection = ({ currentEmail, onSubmit }: ChangeEmailSectionProps) => {
    const [success, setSuccess] = useState(false)
    const [serverError, setServerError] = useState<string | null>(null)

    const {
        register,
        handleSubmit,
        reset,
        formState: { errors, isSubmitting },
    } = useForm<ChangeEmailFormValues>({ resolver: zodResolver(schema) })

    const submit = async (data: ChangeEmailFormValues) => {
        setServerError(null)
        setSuccess(false)
        try {
            await onSubmit(data)
            setSuccess(true)
            reset()
        } catch (e: unknown) {
            setServerError((e as { message?: string })?.message ?? 'Failed to update email')
        }
    }

    return (
        <div className="p-4 border border-gray-200 rounded-xl space-y-4">
            <div>
                <h3 className="font-medium">Change Email</h3>
                {currentEmail && (
                    <p className="text-sm text-gray-500 mt-0.5">Current: {currentEmail}</p>
                )}
            </div>
            {success && (
                <p className="text-green-600 text-sm">Email updated successfully.</p>
            )}
            {serverError && <p className="text-red-500 text-sm">{serverError}</p>}
            <form onSubmit={handleSubmit(submit)} className="space-y-3">
                <div>
                    <label className="block text-sm font-medium mb-1">New Email</label>
                    <input
                        {...register('newEmail')}
                        type="email"
                        autoComplete="email"
                        className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                    />
                    {errors.newEmail && (
                        <p className="text-red-500 text-xs mt-1">{errors.newEmail.message}</p>
                    )}
                </div>
                <div>
                    <label className="block text-sm font-medium mb-1">Current Password</label>
                    <input
                        {...register('password')}
                        type="password"
                        autoComplete="current-password"
                        className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                    />
                    {errors.password && (
                        <p className="text-red-500 text-xs mt-1">{errors.password.message}</p>
                    )}
                </div>
                <button
                    type="submit"
                    disabled={isSubmitting}
                    className="px-4 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 disabled:opacity-50"
                >
                    {isSubmitting ? 'Saving…' : 'Update Email'}
                </button>
            </form>
        </div>
    )
}

export default ChangeEmailSection
```

- [ ] **Step 3: Create `src/features/profile/sections/ChangePasswordSection/index.tsx`**

```typescript
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useState } from 'react'
import type { ChangePasswordSectionProps, ChangePasswordFormValues } from '../../interfaces'

const schema = z
    .object({
        currentPassword: z.string().min(1, 'Current password is required'),
        newPassword: z.string().min(8, 'New password must be at least 8 characters'),
        confirmPassword: z.string().min(1, 'Please confirm your new password'),
    })
    .refine((d) => d.newPassword === d.confirmPassword, {
        message: 'Passwords do not match',
        path: ['confirmPassword'],
    })

const ChangePasswordSection = ({ onSubmit }: ChangePasswordSectionProps) => {
    const [success, setSuccess] = useState(false)
    const [serverError, setServerError] = useState<string | null>(null)

    const {
        register,
        handleSubmit,
        reset,
        formState: { errors, isSubmitting },
    } = useForm<ChangePasswordFormValues>({ resolver: zodResolver(schema) })

    const submit = async (data: ChangePasswordFormValues) => {
        setServerError(null)
        setSuccess(false)
        try {
            await onSubmit(data)
            setSuccess(true)
            reset()
        } catch (e: unknown) {
            setServerError((e as { message?: string })?.message ?? 'Failed to update password')
        }
    }

    return (
        <div className="p-4 border border-gray-200 rounded-xl space-y-4">
            <h3 className="font-medium">Change Password</h3>
            {success && (
                <p className="text-green-600 text-sm">Password updated successfully.</p>
            )}
            {serverError && <p className="text-red-500 text-sm">{serverError}</p>}
            <form onSubmit={handleSubmit(submit)} className="space-y-3">
                <div>
                    <label className="block text-sm font-medium mb-1">Current Password</label>
                    <input
                        {...register('currentPassword')}
                        type="password"
                        autoComplete="current-password"
                        className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                    />
                    {errors.currentPassword && (
                        <p className="text-red-500 text-xs mt-1">
                            {errors.currentPassword.message}
                        </p>
                    )}
                </div>
                <div>
                    <label className="block text-sm font-medium mb-1">New Password</label>
                    <input
                        {...register('newPassword')}
                        type="password"
                        autoComplete="new-password"
                        className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                    />
                    {errors.newPassword && (
                        <p className="text-red-500 text-xs mt-1">{errors.newPassword.message}</p>
                    )}
                </div>
                <div>
                    <label className="block text-sm font-medium mb-1">Confirm New Password</label>
                    <input
                        {...register('confirmPassword')}
                        type="password"
                        autoComplete="new-password"
                        className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                    />
                    {errors.confirmPassword && (
                        <p className="text-red-500 text-xs mt-1">
                            {errors.confirmPassword.message}
                        </p>
                    )}
                </div>
                <button
                    type="submit"
                    disabled={isSubmitting}
                    className="px-4 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 disabled:opacity-50"
                >
                    {isSubmitting ? 'Saving…' : 'Update Password'}
                </button>
            </form>
        </div>
    )
}

export default ChangePasswordSection
```

- [ ] **Step 4: Verify build**

```powershell
npm run build
```

Expected: no TypeScript errors.

- [ ] **Step 5: Commit**

```powershell
git add src/features/profile/sections/
git commit -m "feat: Profile sections — avatar, change email, change password"
```

---

## Task 11: Wire Profile into routes, nav, and i18n

**Files:**
- Modify: `src/configs/routes.config/routes.config.ts`
- Modify: `src/kit/configs/navigation.config/index.ts`
- Modify: `src/kit/configs/navigation-icon.config.tsx`
- Modify: `src/locales/lang/en.json`

- [ ] **Step 1: Add profile route**

In `src/configs/routes.config/routes.config.ts`, add inside `protectedRoutes` after the `activityLog` entry:

```typescript
{
    key: 'profile',
    path: '/profile',
    component: lazy(() => import('@/features/profile')),
    authority: [],
},
```

- [ ] **Step 2: Add profile nav entry**

In `src/kit/configs/navigation.config/index.ts`, add at the end of `navigationConfig` array:

```typescript
{
    key: 'profile',
    path: '/profile',
    title: 'Profile',
    translateKey: 'nav.profile',
    icon: 'profile',
    type: NAV_ITEM_TYPE_ITEM,
    authority: [],
    subMenu: [],
},
```

- [ ] **Step 3: Add profile icon**

In `src/kit/configs/navigation-icon.config.tsx`, add `PiUserCircleDuotone` to the import:

```typescript
import {
    PiHouseLineDuotone,
    PiUsersDuotone,
    PiShieldCheckDuotone,
    PiKeyDuotone,
    PiBuildingsDuotone,
    PiClockCounterClockwiseDuotone,
    PiUserCircleDuotone,
} from 'react-icons/pi'
```

Add to `navigationIcon` object:

```typescript
profile: <PiUserCircleDuotone />,
```

- [ ] **Step 4: Add i18n key**

In `src/locales/lang/en.json`, inside the `"nav"` object add:

```json
"profile": "Profile"
```

- [ ] **Step 5: Verify build**

```powershell
npm run build
```

Expected: no errors.

- [ ] **Step 6: Commit**

```powershell
git add src/configs/routes.config/routes.config.ts src/kit/configs/navigation.config/index.ts src/kit/configs/navigation-icon.config.tsx src/locales/lang/en.json
git commit -m "feat: wire Profile page into router, sidebar nav, and i18n"
```

---

## Task 12: Update `MockApiClient` — new auth paths + profile handlers

After Task 3 renamed auth endpoints, mock mode is broken for auth (mock still matches `/sign-in`, `/sign-up`, `/sign-out`). The login response shape also changed from `{ token, user }` to `{ accessToken }`. Fix both, and add the profile endpoint stubs.

**Files:**
- Modify: `src/infrastructure/http/client/MockApiClient/index.ts`

- [ ] **Step 1: Replace auth handlers with new paths and response shapes**

Find the three blocks in `MockApiClient` that handle `POST /sign-in`, `POST /sign-up`, `POST /sign-out` and replace them:

```typescript
// ── AUTH ──────────────────────────────────────────────────────────────

if (method === 'POST' && path === '/auth/login') {
    const data = body as { email?: string; password?: string }
    const user = signInUserData.find(
        (u) => u.email === data?.email && u.password === data?.password,
    )
    if (!user) {
        return fail(401, 'Invalid email or password!')
    }
    return ok({ accessToken: 'mock-token' }, 200)
}

if (method === 'POST' && path === '/auth/register') {
    const data = body as { email?: string }
    const emailUsed = signInUserData.some((u) => u.email === data?.email)
    if (emailUsed) {
        return fail(400, 'User already exists!')
    }
    return ok('mock-new-user-id', 201)
}

if (method === 'POST' && path === '/auth/logout') {
    return ok(null, 200)
}

if (method === 'POST' && path === '/auth/refresh') {
    return ok({ accessToken: 'mock-token' }, 200)
}
```

Also remove or update the old notification/search handlers if they appear between the auth block and the users block — they can stay if they still use the same paths (those haven't changed).

- [ ] **Step 2: Add profile handlers before the final `fail(404, ...)` line**

```typescript
// ── PROFILE ───────────────────────────────────────────────────────────

if (method === 'POST' && path === '/users/me/change-password') {
    return ok(null, 200, 'Password changed successfully')
}

if (method === 'PUT' && path === '/users/me/email') {
    return ok(null, 200, 'Email changed successfully')
}
```

- [ ] **Step 3: Verify build**

```powershell
npm run build
```

Expected: no errors.

- [ ] **Step 4: Smoke-test mock mode**

```powershell
npm run dev
```

1. Navigate to `http://localhost:5173`. 
2. Sign in (check `src/domain/mock/authData.ts` for credentials).
3. Verify: sign-in works, user appears logged in, sidebar shows all nav items, all 5 feature pages load.
4. Navigate to `/profile`. Verify the three sections render.
5. Test change-password form — submit should succeed (mock returns 200).

- [ ] **Step 5: Commit**

```powershell
git add src/infrastructure/http/client/MockApiClient/index.ts
git commit -m "fix: MockApiClient updated to new auth paths and response shapes + profile handlers"
```

---

## Task 13: Switch to real API

**Files:**
- Create: `.env` (gitignored)
- Modify: `src/configs/app.config.ts`

- [ ] **Step 1: Find the backend port**

Start the backend (`D:\Work\Projects\dotnet-backend-starter`) and note the HTTPS port from its launch output. Typically defined in `launchSettings.json`. Example: `https://localhost:7001`.

- [ ] **Step 2: Create `.env` in the project root**

```
VITE_API_BASE_URL=https://localhost:7001/api/v1
```

Replace `7001` with the actual port. This file is already gitignored (Vite projects ignore `.env` by default; verify `.gitignore` contains `.env`).

- [ ] **Step 3: Set `enableMock: false` in `src/configs/app.config.ts`**

```typescript
const appConfig: AppConfig = {
    apiPrefix: '/api/v1',
    authenticatedEntryPath: '/home',
    unAuthenticatedEntryPath: '/sign-in',
    locale: 'en',
    accessTokenPersistStrategy: 'cookies',
    enableMock: false,
    activeNavTranslation: false,
}
```

- [ ] **Step 4: Start dev server and test**

```powershell
npm run dev
```

Navigate to `http://localhost:5173/sign-in`. Sign in with a real backend user. Verify:
- Login succeeds and redirects to `/home`
- Username/email from the JWT is displayed in the nav header
- Users, Roles, Permissions, Tenants, Activity Log pages all load real data
- Navigate to `/profile` — change password with the real current password, verify login still works after

- [ ] **Step 5: Commit**

```powershell
git add src/configs/app.config.ts
git commit -m "feat: switch to real API (enableMock=false, VITE_API_BASE_URL via .env)"
```

---

## Self-Review

**Spec coverage:**
- ✅ `extractData` `payload` fix — Task 1 (critical blocker)
- ✅ `IUser.isActive`/`isDeleted` nullable — Task 2
- ✅ Auth endpoint paths rewritten — Task 3
- ✅ Auth types aligned to `{ accessToken }` response — Task 4
- ✅ JWT decoder for user info after login — Task 5
- ✅ `AuthService` rewritten — Task 6
- ✅ `AuthProvider` uses new flow, register → auto-login — Task 7
- ✅ Profile API functions — Task 8
- ✅ Profile feature interfaces + hook + page shell — Task 9
- ✅ Profile sections (avatar, change email, change password) — Task 10
- ✅ Profile wired into router, nav, i18n — Task 11
- ✅ MockApiClient updated for new auth paths + profile stubs — Task 12
- ✅ Real API switch + `.env` setup — Task 13

**Type consistency:**
- `SignInResponse.accessToken` — defined Task 4, used in Task 6 (`apiLogin`) and Task 7 (`signIn`) ✅
- `RefreshResponse.accessToken` — defined Task 4, used in Task 6 (`apiRefresh`) ✅
- `endpointConfig.login/register/logout/refresh` — defined Task 3, consumed Task 6 ✅
- `endpointConfig.myChangePassword/myEmail/myAvatar` — defined Task 3, consumed Task 8 ✅
- `extractUserFromJwt` — defined Task 5, imported Task 7 ✅
- `ChangePasswordDto.currentPassword/newPassword` — defined Task 8, consumed Task 9 hook ✅
- `ProfileState` — defined Task 9 interfaces, returned by Task 9 hook, consumed by Task 9 page shell ✅
- `AvatarSectionProps/ChangeEmailSectionProps/ChangePasswordSectionProps` — defined Task 9, used in Task 10 sections ✅
- `apiChangePassword/apiChangeEmail/apiUploadMyAvatar/apiDeleteMyAvatar` — defined Task 8, imported Task 9 hook ✅
