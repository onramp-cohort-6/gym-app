import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    ModeratedContentDto,
    ModerationContentType,
} from '@/infrastructure/api/gym/feedModerationApi'

export type ModerationStatus = ModeratedContentDto['status']

export interface FilterOption<T extends string = string> {
    value: T
    label: string
}

/** An empty value means every type or every status. */
export interface ContentFilterValues {
    type: ModerationContentType | ''
    status: ModerationStatus | ''
}

/** Staff hide and restore content but never write it, so there are no form values. */
export type ContentListState = ListPageState<
    ModeratedContentDto,
    never,
    ContentFilterValues
>

export interface HideDialogState {
    isOpen: boolean
    /** Stays set while the dialog closes, so its text does not vanish first. */
    item: ModeratedContentDto | null
    reason: string
    isSaving: boolean
    setReason: (reason: string) => void
    cancel: () => void
    confirm: () => Promise<void>
}

export interface FeedModerationState {
    state: ContentListState
    columns: ColumnDef<ModeratedContentDto>[]
    typeOptions: FilterOption<ContentFilterValues['type']>[]
    statusOptions: FilterOption<ContentFilterValues['status']>[]
    hideDialog: HideDialogState
    askHide: (item: ModeratedContentDto) => void
    /** The item being restored, or null. */
    restoringId: string | null
    restore: (item: ModeratedContentDto) => Promise<void>
}

export interface ContentFiltersProps {
    filters: ContentFilterValues
    typeOptions: FilterOption<ContentFilterValues['type']>[]
    statusOptions: FilterOption<ContentFilterValues['status']>[]
    onChange: (patch: Partial<ContentFilterValues>) => void
}

export type HideDialogProps = HideDialogState
