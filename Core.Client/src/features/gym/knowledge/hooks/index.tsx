import { useCallback, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import Notification from '@/kit/ui/Notification'
import Tag from '@/kit/ui/Tag'
import toast from '@/kit/ui/toast'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { NotImplementedError } from '@/core'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import {
    apiCreateKnowledgeDocument,
    apiDeleteKnowledgeDocument,
    apiGetKnowledgeDocuments,
    apiReindexKnowledgeDocument,
    apiUpdateKnowledgeDocument,
} from '@/infrastructure/api/gym/knowledgeApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import useEditedDocument from './useEditedDocument'
import useIndexingWatch from './useIndexingWatch'
import useTestSearch from './useTestSearch'
import { uploadPdf } from './uploadPdf'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    KnowledgeDocumentRowDto,
    KnowledgeDocumentStatus,
} from '@/infrastructure/api/gym/knowledgeApi'
import type {
    DocumentValues,
    KnowledgeFilters,
    KnowledgeState,
} from '../interfaces'

const INITIAL_FILTERS: KnowledgeFilters = { status: '' }

const STATUS_CLASS: Record<KnowledgeDocumentStatus, string> = {
    Draft: '',
    Indexing:
        'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-300',
    Indexed:
        'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300',
    Failed: 'bg-red-100 text-red-600 dark:bg-red-500/20 dark:text-red-300',
}

export default function useKnowledge(): KnowledgeState {
    const { t } = useTranslation()
    const [reindexingId, setReindexingId] = useState<string | null>(null)
    const testSearch = useTestSearch()

    const labels = useMemo(
        () => ({
            add: t('gym.knowledge.add'),
            edit: t('gym.knowledge.edit'),
            remove: t('gym.knowledge.remove'),
            cancel: t('gym.knowledge.cancel'),
            save: t('gym.knowledge.save'),
            searchPlaceholder: t('gym.knowledge.searchTitles'),
            createTitle: t('gym.knowledge.add'),
            editTitle: t('gym.knowledge.edit'),
            removeTitle: t('gym.knowledge.removeTitle'),
            removeMessage: (name: string) =>
                t('gym.knowledge.removeMessage', {
                    name,
                    interpolation: { escapeValue: false },
                }),
            created: t('gym.knowledge.created'),
            updated: t('gym.knowledge.updated'),
            removed: t('gym.knowledge.removed'),
            saveFailed: t('gym.knowledge.saveFailed'),
            removeFailed: t('gym.knowledge.removeFailed'),
            loadFailed: t('gym.knowledge.loadFailed'),
            retry: t('gym.knowledge.retry'),
        }),
        [t],
    )

    const state = useListPage<
        KnowledgeDocumentRowDto,
        DocumentValues,
        KnowledgeFilters
    >({
        getId: (row) => row.id,
        getName: (row) => row.title,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, search, filters }) =>
            apiGetKnowledgeDocuments({
                page,
                pageSize,
                search,
                status: filters.status || undefined,
            }),
        create: async ({ file, ...values }) =>
            apiCreateKnowledgeDocument(
                file
                    ? {
                          ...values,
                          sourceType: 'Upload',
                          content: null,
                          mediaAssetId: await uploadPdf(file),
                      }
                    : { ...values, mediaAssetId: null },
            ),
        update: (row, { title, sourceType, language, content }) =>
            apiUpdateKnowledgeDocument(row.id, {
                title,
                sourceType,
                language,
                // An uploaded file keeps its file and has no text of its own.
                content: row.sourceType === 'Upload' ? null : content,
                mediaAssetId: edited.document?.mediaAssetId ?? null,
            }),
        remove: (row) => apiDeleteKnowledgeDocument(row.id),
    })
    const { reload } = state.list

    const edited = useEditedDocument(state.drawer.item)
    useIndexingWatch(state.list.items, reload)

    const reindex = useCallback(
        async (row: KnowledgeDocumentRowDto) => {
            setReindexingId(row.id)
            try {
                await apiReindexKnowledgeDocument(row.id)
                toast.push(
                    <Notification
                        title={t('gym.knowledge.reindexStarted')}
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
                reload()
            } catch (error) {
                showApiErrorToast(error, t('gym.knowledge.reindexFailed'))
            } finally {
                setReindexingId(null)
            }
        },
        [reload, t],
    )

    const columns: ColumnDef<KnowledgeDocumentRowDto>[] = useMemo(
        () => [
            {
                id: 'title',
                header: t('gym.knowledge.titleField'),
                cell: ({ row: { original } }) => (
                    <span className="font-semibold" dir="auto">
                        {original.title}
                    </span>
                ),
            },
            {
                id: 'type',
                header: t('gym.knowledge.type'),
                cell: ({ row: { original } }) =>
                    t(`gym.knowledge.types.${original.sourceType}`),
            },
            {
                id: 'language',
                header: t('gym.knowledge.language'),
                cell: ({ row: { original } }) =>
                    t(`gym.knowledge.languages.${original.language}`, {
                        defaultValue: original.language,
                    }),
            },
            {
                id: 'status',
                header: t('gym.knowledge.status'),
                cell: ({ row: { original } }) => (
                    <Tag className={STATUS_CLASS[original.status]}>
                        {t(`gym.knowledge.statuses.${original.status}`)}
                    </Tag>
                ),
            },
            {
                id: 'indexedAt',
                header: t('gym.knowledge.indexedAt'),
                cell: ({ row: { original } }) =>
                    original.indexedAt
                        ? dayjs(parseTimestamp(original.indexedAt)).format(
                              'D MMM YYYY, HH:mm',
                          )
                        : t('gym.knowledge.never'),
            },
        ],
        [t],
    )

    const statusOptions = useMemo(
        () => [
            { value: '' as const, label: t('gym.knowledge.allStatuses') },
            ...(Object.keys(STATUS_CLASS) as KnowledgeDocumentStatus[]).map(
                (value) => ({
                    value,
                    label: t(`gym.knowledge.statuses.${value}`),
                }),
            ),
        ],
        [t],
    )

    const isUnavailable = state.list.error instanceof NotImplementedError

    return {
        state: isUnavailable
            ? {
                  ...state,
                  labels: {
                      ...state.labels,
                      loadFailed: t('gym.knowledge.unavailable'),
                  },
              }
            : state,
        columns,
        statusOptions,
        edited,
        reindexingId,
        reindex,
        testSearch,
    }
}
