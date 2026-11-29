import { z } from 'zod'
import i18n from '@/locales'
import type { RefinementCtx } from 'zod'

/**
 * The backend's username rules (letters, digits, dot, underscore, hyphen; no
 * `@`, no spaces; 3–50 chars; compared case-insensitively) mirrored client-side
 * so every form validates the same way. The backend stays the final judge —
 * this only catches obvious mistakes before submit.
 *
 * `validateUsername` returns the locale key of the violated rule, or null when
 * the value is valid — or empty/whitespace (username is optional in most forms;
 * required-ness is the form's own check).
 */
export const USERNAME_MIN_LENGTH = 3
export const USERNAME_MAX_LENGTH = 50
const USERNAME_PATTERN = /^[A-Za-z0-9._-]+$/

export const USERNAME_MESSAGE_KEYS = {
    tooShort: 'username.tooShort',
    tooLong: 'username.tooLong',
    invalidCharacters: 'username.invalidCharacters',
} as const

export function validateUsername(
    value: string | null | undefined,
): string | null {
    const username = (value ?? '').trim()
    if (!username) return null
    if (!USERNAME_PATTERN.test(username)) {
        return USERNAME_MESSAGE_KEYS.invalidCharacters
    }
    if (username.length < USERNAME_MIN_LENGTH) {
        return USERNAME_MESSAGE_KEYS.tooShort
    }
    if (username.length > USERNAME_MAX_LENGTH) {
        return USERNAME_MESSAGE_KEYS.tooLong
    }
    return null
}

/**
 * zod `superRefine` adapter for `validateUsername` — pins the violated rule's
 * translated message on the field being refined. Use it in every form so the
 * rules live in exactly one place.
 */
export function usernameRuleRefinement(
    value: string | null | undefined,
    ctx: RefinementCtx,
): void {
    const key = validateUsername(value)
    if (key) {
        ctx.addIssue({ code: 'custom', message: i18n.t(key) })
    }
}

/** Optional username shared by the forms that allow an empty value. */
export const optionalUsernameSchema = z
    .string()
    .trim()
    .optional()
    .superRefine(usernameRuleRefinement)

/** Stable prefix of the backend's username failure codes — 409
 * `Username.Taken` (message already ends with up to three suggestions) and 422
 * `Username.Invalid` / `Username.Reserved`. The message is shown as is. */
export const USERNAME_ERROR_CODE_PREFIX = 'Username.'
