/**
 * Matches the backend's Gender enum exactly (confirmed: 0 = Male, 1 = Female
 * — no "unspecified"/"other" member exists on the backend).
 */
export const GENDER_OPTIONS = [
    { value: 0, label: 'Male' },
    { value: 1, label: 'Female' },
] as const

export type Gender = (typeof GENDER_OPTIONS)[number]['value']

export function genderLabel(gender: Gender | null | undefined): string | null {
    return GENDER_OPTIONS.find((o) => o.value === gender)?.label ?? null
}
