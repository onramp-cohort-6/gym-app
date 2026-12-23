import type { UseFormReturn } from 'react-hook-form'

/** `forbidden`: the caller is not a gym admin. `unavailable`: the server has no real answer for this route yet (501). */
export type GymSettingsStatus =
    'loading' | 'ready' | 'forbidden' | 'unavailable' | 'error'

/** Numbers stay text while they are typed; the hook converts them. */
export interface GymSettingsFormValues {
    address: string
    phone: string
    description: string
    latitude: string
    longitude: string
    checkInRadiusMeters: string
    bookingCancelWindowHours: string
    partnerRequestExpiryDays: string
    declineWaitDays: string
    joinRequiresApproval: boolean
}

export type GymSettingsTextField = Exclude<
    keyof GymSettingsFormValues,
    'joinRequiresApproval'
>

export interface GymSettingsState {
    status: GymSettingsStatus
    workspaceId: string
    form: UseFormReturn<GymSettingsFormValues>
    isSaving: boolean
    reload: () => void
    save: () => void
}

export interface GymSettingsFormProps {
    form: UseFormReturn<GymSettingsFormValues>
    isSaving: boolean
    onSave: () => void
}

export interface GymSettingsFieldProps {
    form: UseFormReturn<GymSettingsFormValues>
    name: GymSettingsTextField
    label: string
    hint?: string
    textArea?: boolean
    inputMode?: 'numeric' | 'text' | 'tel'
    /** Numbers and phone numbers read left to right in Arabic too. */
    ltr?: boolean
}

export interface LoadMessageProps {
    status: Exclude<GymSettingsStatus, 'ready'>
    onRetry: () => void
}
