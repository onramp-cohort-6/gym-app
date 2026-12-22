import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import usePagedList from '@/hooks/usePagedList'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type {
    ListPageLabels,
    ListPageState,
    UseListPageOptions,
} from '../interfaces'

const DEFAULT_LABELS: ListPageLabels = {
    add: 'Add',
    edit: 'Edit',
    remove: 'Delete',
    cancel: 'Cancel',
    save: 'Save',
    searchPlaceholder: 'Search...',
    createTitle: 'Create',
    editTitle: 'Edit',
    removeTitle: 'Delete',
    removeMessage: (name) =>
        `Are you sure you want to delete ${name}? This cannot be undone.`,
    created: 'Created',
    updated: 'Saved',
    removed: 'Deleted',
    saveFailed: 'Could not save. Try again.',
    removeFailed: 'Could not delete. Try again.',
    loadFailed: 'Could not load the list.',
    retry: 'Try again',
}

const pushSuccess = (title: string) =>
    toast.push(createElement(Notification, { title, type: 'success' }), {
        placement: 'top-center',
    })

/**
 * State of one admin list page: the paged and searchable list, its filters, the create/edit drawer and the
 * delete confirmation. The API calls come in as options, so a page for a new resource is its columns, a form
 * and a few functions.
 */
export default function useListPage<
    T,
    TValues,
    TFilters extends object = Record<string, never>,
>({
    fetchPage,
    getId,
    getName,
    initialFilters,
    create,
    update,
    remove,
    labels: labelOverrides,
    enabled = true,
    pageSize: initialPageSize = 20,
}: UseListPageOptions<T, TValues, TFilters>): ListPageState<
    T,
    TValues,
    TFilters
> {
    const emptyFilters = useMemo(
        () => (initialFilters ?? {}) as TFilters,
        [initialFilters],
    )
    const [filters, setFiltersState] = useState<TFilters>(emptyFilters)
    const [pageSize, setPageSizeState] = useState(initialPageSize)

    const [drawerOpen, setDrawerOpen] = useState(false)
    const [editing, setEditing] = useState<T | null>(null)
    const [isSubmitting, setIsSubmitting] = useState(false)
    // A second submit (a fast double Enter) is ignored while one is in flight; state alone updates too late.
    const submitting = useRef(false)
    const [removing, setRemoving] = useState<T | null>(null)
    const [isRemoving, setIsRemoving] = useState(false)
    const removingNow = useRef(false)

    const labels = useMemo(
        () => ({ ...DEFAULT_LABELS, ...labelOverrides }),
        [labelOverrides],
    )

    const list = usePagedList<T>({
        enabled,
        pageSize,
        filterKey: JSON.stringify(filters),
        fetchPage: (params) => fetchPage({ ...params, filters }),
    })
    const { reload, setPage } = list

    const setFilters = useCallback(
        (patch: Partial<TFilters>) =>
            setFiltersState((current) => ({ ...current, ...patch })),
        [],
    )
    const resetFilters = useCallback(
        () => setFiltersState(emptyFilters),
        [emptyFilters],
    )
    const setPageSize = useCallback(
        (size: number) => {
            setPageSizeState(size)
            setPage(1)
        },
        [setPage],
    )

    const closeDrawer = useCallback(() => {
        setDrawerOpen(false)
        setEditing(null)
    }, [])

    const submit = useCallback(
        async (values: TValues): Promise<boolean> => {
            if (submitting.current) return false
            submitting.current = true
            setIsSubmitting(true)
            try {
                if (editing) {
                    if (!update) return false
                    await update(editing, values)
                    pushSuccess(labels.updated)
                } else {
                    if (!create) return false
                    await create(values)
                    pushSuccess(labels.created)
                }
                closeDrawer()
                reload()
                return true
            } catch (error) {
                // The drawer stays open with the typed values, so nothing is lost.
                showApiErrorToast(error, labels.saveFailed)
                return false
            } finally {
                submitting.current = false
                setIsSubmitting(false)
            }
        },
        [editing, create, update, labels, closeDrawer, reload],
    )

    const confirmRemoval = useCallback(async () => {
        if (!removing || !remove || removingNow.current) return
        removingNow.current = true
        setIsRemoving(true)
        try {
            await remove(removing)
            // Only close the dialog if it still belongs to this row.
            setRemoving((current) => (current === removing ? null : current))
            pushSuccess(labels.removed)
            reload()
        } catch (error) {
            showApiErrorToast(error, labels.removeFailed)
        } finally {
            removingNow.current = false
            setIsRemoving(false)
        }
    }, [removing, remove, labels, reload])

    return {
        list,
        filters,
        setFilters,
        resetFilters,
        drawer: {
            isOpen: drawerOpen,
            item: editing,
            isSubmitting,
            openCreate: () => {
                setEditing(null)
                setDrawerOpen(true)
            },
            openEdit: (item) => {
                setEditing(item)
                setDrawerOpen(true)
            },
            close: closeDrawer,
        },
        removal: {
            item: removing,
            isRemoving,
            open: setRemoving,
            close: () => setRemoving(null),
            confirm: confirmRemoval,
        },
        submit,
        setPageSize,
        labels,
        getId,
        getName,
        canCreate: Boolean(create),
        canEdit: Boolean(update),
        canRemove: Boolean(remove),
    }
}
