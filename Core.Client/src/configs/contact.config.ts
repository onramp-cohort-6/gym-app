/**
 * Where a gym owner reaches us (shown on the sign-in page as "Contact us"). One place to change it.
 * Empty until the contact is decided: while it is empty, or if it is not an allowed kind, the sign-in page shows
 * "Contact us." as plain text, not a link. Allowed: `mailto:...` or `https://wa.me/...`.
 */
export const CONTACT_URL = ''

export type ContactLink = { href: string; external: boolean }

/** The link for `url`, or null unless it is a mailto: or https://wa.me/ address (nothing else becomes a link). */
export function toContactLink(url: string): ContactLink | null {
    const value = url.trim()
    if (/^mailto:[^\s@]+@[^\s@]+$/i.test(value))
        return { href: value, external: false }
    if (/^https:\/\/wa\.me\/[0-9]+(\?[^\s]*)?$/i.test(value))
        return { href: value, external: true }
    return null
}
