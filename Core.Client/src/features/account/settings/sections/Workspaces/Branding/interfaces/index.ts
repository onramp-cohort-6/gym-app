export interface BrandingProps {
    /** The workspace being managed; branding is only editable while it is the session workspace. */
    workspaceId: string
    /** Only load while the surrounding drawer is open. */
    open: boolean
    /** True when `workspaceId` is the caller's current (session) workspace. */
    isCurrent: boolean
    /** A gym needs a time zone: it cannot be cleared, and saving without one is blocked. */
    requireTimeZone?: boolean
    /** Called after a successful save/upload/removal so the lists around it can refresh. */
    onChanged: () => void
}

export interface BrandingOption {
    value: string
    label: string
}

export interface BrandingState {
    isLoading: boolean
    isSaving: boolean
    isLogoBusy: boolean
    displayName: string
    timeZone: string | null
    currency: string | null
    logoUrl: string | null
    timeZoneOptions: BrandingOption[]
    currencyOptions: BrandingOption[]
    isDirty: boolean
    isTimeZoneMissing: boolean
    onDisplayNameChange: (value: string) => void
    onTimeZoneChange: (value: string | null) => void
    onCurrencyChange: (value: string | null) => void
    onSave: () => Promise<void>
    onUploadLogo: (file: File) => Promise<void>
    onRemoveLogo: () => Promise<void>
}
