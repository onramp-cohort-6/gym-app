import type { UseFormReturn } from 'react-hook-form'
import type {
    DirectoryOptionDto,
    DirectoryOptionsDto,
    GymListingDto,
} from '@/infrastructure/api/gym/directoryApi'

/** `forbidden`: the caller is not a gym admin. `unavailable`: the server has no real answer for this route yet (501). */
export type ListingStatus =
    'loading' | 'ready' | 'forbidden' | 'unavailable' | 'error'

/** One opening range as typed; `HH:mm` or empty. */
export interface OpeningRange {
    opensAt: string
    closesAt: string
}

export interface ListingFormValues {
    isListed: boolean
    showPhone: boolean
    description: string
    city: string
    area: string
    address: string
    latitude: string
    longitude: string
    /** Seven days, Sunday first; a day without a range is closed. */
    days: OpeningRange[][]
    amenities: string[]
}

export type ListingTextField =
    'description' | 'area' | 'address' | 'latitude' | 'longitude'

/** What the public sees but this form does not edit: workspace and gym settings change these. */
export type ListingReadOnly = Pick<GymListingDto, 'name' | 'logoUrl' | 'phone'>

export type RequiredListingField = 'city' | 'address' | 'latitude' | 'longitude'

export interface DirectoryListingState {
    status: ListingStatus
    workspaceId: string
    form: UseFormReturn<ListingFormValues>
    options: DirectoryOptionsDto
    info: ListingReadOnly
    isSaving: boolean
    reload: () => void
    /** Reads the name and logo again without touching what is typed. */
    refreshInfo: () => void
    save: () => void
}

export interface ListingFormProps {
    form: UseFormReturn<ListingFormValues>
    options: DirectoryOptionsDto
    phone: string | null
    isSaving: boolean
    onSave: () => void
}

export interface ListingFieldProps {
    form: UseFormReturn<ListingFormValues>
    name: ListingTextField
    label: string
    hint?: string
    textArea?: boolean
    /** Numbers read left to right in Arabic too. */
    ltr?: boolean
}

export interface HoursEditorProps {
    form: UseFormReturn<ListingFormValues>
}

export interface PreviewProps {
    form: UseFormReturn<ListingFormValues>
    options: DirectoryOptionsDto
    info: ListingReadOnly
}

export interface OptionChoice extends DirectoryOptionDto {
    value: string
    label: string
}

export interface LoadMessageProps {
    status: Exclude<ListingStatus, 'ready'>
    onRetry: () => void
}
