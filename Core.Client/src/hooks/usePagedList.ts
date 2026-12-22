import { useCallback, useEffect, useRef, useState } from 'react'
import type { PageParams, PagedResult } from '@/infrastructure/api/utils/paging'

export interface UsePagedListOptions<T> {
    /** Nothing is fetched while false (a closed drawer, a hidden tab, a coming-soon feature). */
    enabled: boolean
    /** Identity of the list (for example a workspace id): a change goes back to page 1 and clears the search. */
    resetKey?: string
    /** Identity of the active filters: a change goes back to page 1 and keeps the search. */
    filterKey?: string
    /** Bump to refetch the current page (for example after an invite was sent). */
    refreshKey?: number
    pageSize?: number
    /** Debounce of the search box in milliseconds. */
    searchDelayMs?: number
    fetchPage: (params: PageParams) => Promise<PagedResult<T>>
}

export interface PagedListState<T> {
    items: T[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
    /** What the search box shows right now (applied to the list after a short pause). */
    searchInput: string
    isLoading: boolean
    /** What the last request threw, or null. Cleared when a new request starts. An empty list with an error is a failed load, not an empty list. */
    error: unknown
    setPage: (page: number) => void
    setSearchInput: (value: string) => void
    /** Refetches the current page; goes to the last page when this one no longer exists. */
    reload: () => void
}

/**
 * One server-paged list with optional debounced search: owns page, search, loading and stale-response handling,
 * so every admin list that can exceed a page behaves the same way.
 */
export default function usePagedList<T>({
    enabled,
    resetKey = '',
    filterKey = '',
    refreshKey = 0,
    pageSize = 20,
    searchDelayMs = 400,
    fetchPage,
}: UsePagedListOptions<T>): PagedListState<T> {
    const [items, setItems] = useState<T[]>([])
    const [page, setPage] = useState(1)
    const [totalCount, setTotalCount] = useState(0)
    const [totalPages, setTotalPages] = useState(0)
    const [searchInput, setSearchInput] = useState('')
    const [appliedSearch, setAppliedSearch] = useState('')
    const [isLoading, setIsLoading] = useState(false)
    const [error, setError] = useState<unknown>(null)
    const [reloadToken, setReloadToken] = useState(0)

    const fetchRef = useRef(fetchPage)
    fetchRef.current = fetchPage
    const requestId = useRef(0)

    // A different list starts from the top with an empty search.
    useEffect(() => {
        setPage(1)
        setSearchInput('')
        setAppliedSearch('')
    }, [resetKey])

    // A different filter set starts from the top; the search text stays. Adjusted while rendering (not in an
    // effect), so the fetch below never runs once with the new filters and the old page.
    const [seenFilterKey, setSeenFilterKey] = useState(filterKey)
    if (seenFilterKey !== filterKey) {
        setSeenFilterKey(filterKey)
        setPage(1)
    }

    // The search box applies after a pause, and always restarts at page 1.
    useEffect(() => {
        if (searchInput === appliedSearch) return
        const timer = setTimeout(() => {
            setAppliedSearch(searchInput)
            setPage(1)
        }, searchDelayMs)
        return () => clearTimeout(timer)
    }, [searchInput, appliedSearch, searchDelayMs])

    useEffect(() => {
        if (!enabled) return
        const id = ++requestId.current
        setIsLoading(true)
        setError(null)
        fetchRef
            .current({ page, pageSize, search: appliedSearch || undefined })
            .then((result) => {
                if (id !== requestId.current) return
                if (
                    result.items.length === 0 &&
                    result.totalPages > 0 &&
                    page > result.totalPages
                ) {
                    // The page we were on vanished (rows were removed): show the last one that exists.
                    setPage(result.totalPages)
                    return
                }
                setItems(result.items)
                setTotalCount(result.totalCount)
                setTotalPages(result.totalPages)
            })
            .catch((caught: unknown) => {
                if (id !== requestId.current) return
                setError(caught ?? new Error('Load failed'))
                setItems([])
                setTotalCount(0)
                setTotalPages(0)
            })
            .finally(() => {
                if (id === requestId.current) setIsLoading(false)
            })
    }, [
        enabled,
        page,
        pageSize,
        appliedSearch,
        refreshKey,
        reloadToken,
        resetKey,
        filterKey,
    ])

    const reload = useCallback(() => setReloadToken((value) => value + 1), [])

    return {
        items,
        page,
        pageSize,
        totalCount,
        totalPages,
        searchInput,
        isLoading,
        error,
        setPage,
        setSearchInput,
        reload,
    }
}
