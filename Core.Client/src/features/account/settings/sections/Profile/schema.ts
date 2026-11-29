import { z } from 'zod'
import { optionalUsernameSchema } from '@/utils/usernameRules'

/** Today as YYYY-MM-DD in the viewer's own timezone (what the native date input compares against). */
export const todayLocalIso = (): string => {
    const now = new Date()
    const month = String(now.getMonth() + 1).padStart(2, '0')
    const day = String(now.getDate()).padStart(2, '0')
    return `${now.getFullYear()}-${month}-${day}`
}

export const BIRTHDAY_MIN = '1900-01-01'

export const profileFormSchema = z.object({
    firstName: z.string().min(1, 'First name required'),
    lastName: z.string().min(1, 'Last name required'),
    // Read-only field (see input below) — never required, never submitted.
    email: z.string().optional(),
    // Not confirmed on the backend yet — see ProfileFormValues doc comment.
    username: optionalUsernameSchema,
    birthday: z
        .string()
        .optional()
        .refine((val) => !val || /^\d{4}-\d{2}-\d{2}$/.test(val), {
            message: 'Use YYYY-MM-DD format',
        })
        // Typing only the day and month leaves the date input on the CURRENT year, which is
        // usually a future date: say so clearly instead of waiting for the server to refuse it.
        .refine((val) => !val || val <= todayLocalIso(), {
            message: 'Birthday cannot be in the future — check the year',
        })
        .refine((val) => !val || val >= BIRTHDAY_MIN, {
            message: 'Birthday is too far in the past — check the year',
        }),
    // 0 = Male, 1 = Female (confirmed backend enum) — null when unset.
    gender: z
        .union([z.literal(0), z.literal(1)])
        .nullable()
        .optional(),
})

// The form itself tolerates missing fields (a partially-filled GET response
// shouldn't block rendering); ProfileFormValues (the actual API contract)
// requires every field, so submit fills in '' for anything untouched.
export type ProfileFormSchema = z.infer<typeof profileFormSchema>
