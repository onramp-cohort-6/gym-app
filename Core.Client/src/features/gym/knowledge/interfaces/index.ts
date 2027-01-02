import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    KnowledgeDocumentDto,
    KnowledgeDocumentRowDto,
    KnowledgeDocumentStatus,
    KnowledgeSearchHitDto,
} from '@/infrastructure/api/gym/knowledgeApi'

export type KnowledgeSourceType = KnowledgeDocumentRowDto['sourceType']

export interface KnowledgeOption<T extends string = string> {
    value: T
    label: string
}

export interface KnowledgeFilters {
    /** Empty means every status. */
    status: KnowledgeDocumentStatus | ''
}

export interface DocumentValues {
    title: string
    sourceType: KnowledgeSourceType
    language: string
    content: string
    /** A chosen PDF. It replaces the type and the text. */
    file: File | null
}

export type KnowledgeListState = ListPageState<
    KnowledgeDocumentRowDto,
    DocumentValues,
    KnowledgeFilters
>

/** The document open in the edit drawer. A list row has no text, so it is read when the drawer opens. */
export interface EditedDocumentState {
    document: KnowledgeDocumentDto | null
    hasFailed: boolean
    retry: () => void
}

export interface TestSearchState {
    query: string
    setQuery: (query: string) => void
    /** Null until the first search. */
    hits: KnowledgeSearchHitDto[] | null
    /** A text to show instead of results, or null. */
    error: string | null
    isSearching: boolean
    search: () => Promise<void>
}

export interface KnowledgeState {
    state: KnowledgeListState
    columns: ColumnDef<KnowledgeDocumentRowDto>[]
    statusOptions: KnowledgeOption<KnowledgeFilters['status']>[]
    edited: EditedDocumentState
    /** The document whose re-index request is running, or null. */
    reindexingId: string | null
    reindex: (row: KnowledgeDocumentRowDto) => Promise<void>
    testSearch: TestSearchState
}

export interface StatusFilterProps {
    value: KnowledgeFilters['status']
    options: KnowledgeOption<KnowledgeFilters['status']>[]
    onChange: (status: KnowledgeFilters['status']) => void
}

export interface DocumentFormProps extends ListPageFormContext<
    KnowledgeDocumentRowDto,
    DocumentValues
> {
    edited: EditedDocumentState
}

export type TestSearchProps = TestSearchState
