import type { Direction } from '@/kit/types/theme'

export type Language = {
    code: string
    /** The language's own name, shown the same way whatever language is active. */
    label: string
    /** File name under public/img/countries. */
    flag: string
    direction: Direction
}

export const languages: Language[] = [
    { code: 'en', label: 'English', flag: 'US', direction: 'ltr' },
    { code: 'ar', label: 'العربية', flag: 'SA', direction: 'rtl' },
]
