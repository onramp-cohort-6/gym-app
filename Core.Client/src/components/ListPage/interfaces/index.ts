import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type { PagedListState } from '@/hooks/usePagedList'
import type { PageParams, PagedResult } from '@/infrastructure/api/utils/paging'

/** Every text the pattern shows. Pass translated strings; any key left out falls back to English. */
export interface ListPageLabels {
    add: string
    edit: string
    remove: string
    cancel: string
    save: string
    searchPlaceholder: string
    createTitle: string
    editTitle: string
    removeTitle: string
    removeMessage: (itemName: string) => string
    created: string
    updated: string
    removed: string
    saveFailed: string
    removeFailed: string
    loadFailed: string
    retry: string
}

/** What one page request carries: the paging and search of the shared list, plus the active filters. */
export interface ListPageRequest<TFilters extends object> extends PageParams {
    filters: TFilters
}

export interface UseListPageOptions<
    T,
    TValues,
    TFilters extends object = Record<string, never>,
> {
    /** Reads one page. Pass the API function here, so the pattern never depends on one backend route. */
    fetchPage: (request: ListPageRequest<TFilters>) => Promise<PagedResult<T>>
    /** A stable id for a row. */
    getId: (item: T) => string
    /** A short name for a row, used in the delete question. */
    getName: (item: T) => string
    /** The filters at first load. Every key is sent on every request. */
    initialFilters?: TFilters
    /** Leave out to hide the Add button. */
    create?: (values: TValues) => Promise<unknown>
    /** Leave out to hide the Edit action. */
    update?: (item: T, values: TValues) => Promise<unknown>
    /** Leave out to hide the Delete action. */
    remove?: (item: T) => Promise<unknown>
    labels?: Partial<ListPageLabels>
    /** Nothing is fetched while false (a coming-soon feature, a hidden tab). */
    enabled?: boolean
    pageSize?: number
}

export interface ListPageDrawerState<T> {
    isOpen: boolean
    /** The row being edited, or null while creating. */
    item: T | null
    isSubmitting: boolean
    openCreate: () => void
    openEdit: (item: T) => void
    close: () => void
}

export interface ListPageRemovalState<T> {
    /** The row waiting for the delete confirmation; null when no dialog is open. */
    item: T | null
    isRemoving: boolean
    open: (item: T) => void
    close: () => void
    confirm: () => Promise<void>
}

/** Everything the page needs, returned by `useListPage`. */
export interface ListPageState<
    T,
    TValues,
    TFilters extends object = Record<string, never>,
> {
    list: PagedListState<T>
    filters: TFilters
    setFilters: (patch: Partial<TFilters>) => void
    resetFilters: () => void
    drawer: ListPageDrawerState<T>
    removal: ListPageRemovalState<T>
    /** Saves the drawer form: create or update, then a toast and a reload. Resolves true when it worked. */
    submit: (values: TValues) => Promise<boolean>
    setPageSize: (size: number) => void
    labels: ListPageLabels
    getId: (item: T) => string
    getName: (item: T) => string
    canCreate: boolean
    canEdit: boolean
    canRemove: boolean
}

/** What the drawer hands to the form section. */
export interface ListPageFormContext<T, TValues> {
    item: T | null
    isSubmitting: boolean
    onSubmit: (values: TValues) => Promise<boolean>
    onCancel: () => void
}

export interface ListPageProps<
    T,
    TValues,
    TFilters extends object = Record<string, never>,
> {
    title: string
    state: ListPageState<T, TValues, TFilters>
    columns: ColumnDef<T>[]
    /** The form inside the drawer. It owns its fields and calls `onSubmit` with the values. */
    renderForm: (context: ListPageFormContext<T, TValues>) => ReactNode
    /** Filter controls shown next to the search box. They read and write `state.filters`. */
    filtersSlot?: ReactNode
    /** Extra buttons in each row's actions cell, before Edit and Delete. */
    rowActions?: (item: T) => ReactNode
    drawerWidth?: number
    /** Show the search box (default true). Turn it off for endpoints that take no search, such as cursor-paged lists. */
    searchable?: boolean
    pageSizes?: number[]
}

export interface ConfirmRemoveDialogProps {
    isOpen: boolean
    title: string
    message: string
    confirmText: string
    cancelText: string
    isRemoving: boolean
    onConfirm: () => void
    onCancel: () => void
}
