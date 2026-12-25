import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { NotImplementedError } from '@/core'
import { apiGetModeratedContent } from '@/infrastructure/api/gym/feedModerationApi'
import { formatApiDateTime } from '@/utils/parseApiDate'
import useModerationActions from './useModerationActions'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ModeratedContentDto,
    ModerationContentType,
} from '@/infrastructure/api/gym/feedModerationApi'
import type {
    ContentFilterValues,
    FeedModerationState,
    ModerationStatus,
} from '../interfaces'

const INITIAL_FILTERS: ContentFilterValues = { type: '', status: '' }

const TYPES: ModerationContentType[] = ['Post', 'Reel', 'Story', 'Comment']
const STATUSES: ModerationStatus[] = ['Published', 'Hidden', 'Deleted']

const HIDDEN_CLASS =
    'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-300'

export default function useFeedModeration(): FeedModerationState {
    const { t } = useTranslation()

    const labels = useMemo(
        () => ({
            loadFailed: t('gym.feedModeration.loadFailed'),
            retry: t('gym.feedModeration.retry'),
        }),
        [t],
    )

    const state = useListPage<ModeratedContentDto, never, ContentFilterValues>({
        getId: (item) => item.id,
        getName: (item) => item.preview ?? item.author.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            apiGetModeratedContent({
                page,
                pageSize,
                type: filters.type || undefined,
                status: filters.status || undefined,
            }),
    })
    const actions = useModerationActions(state.list.reload)

    const columns: ColumnDef<ModeratedContentDto>[] = useMemo(
        () => [
            {
                id: 'content',
                header: t('gym.feedModeration.content'),
                cell: ({ row: { original } }) => (
                    <div className="flex min-w-60 items-center gap-3">
                        {original.thumbnailUrl && (
                            <img
                                src={original.thumbnailUrl}
                                alt=""
                                loading="lazy"
                                className="h-14 w-14 shrink-0 rounded-lg bg-gray-100 object-cover dark:bg-gray-700"
                            />
                        )}
                        {original.preview ? (
                            <p
                                className="heading-text line-clamp-3 break-words"
                                dir="auto"
                            >
                                {original.preview}
                            </p>
                        ) : (
                            <p className="italic">
                                {t('gym.feedModeration.noText')}
                            </p>
                        )}
                    </div>
                ),
            },
            {
                id: 'type',
                header: t('gym.feedModeration.type'),
                cell: ({ row: { original } }) =>
                    t(`gym.feedModeration.types.${original.type}`),
            },
            {
                id: 'author',
                header: t('gym.feedModeration.author'),
                cell: ({ row: { original } }) => (
                    <div className="flex items-center gap-2">
                        <Avatar
                            size={28}
                            shape="circle"
                            src={original.author.avatarUrl ?? undefined}
                            alt=""
                        >
                            {original.author.displayName.charAt(0)}
                        </Avatar>
                        <span dir="auto">{original.author.displayName}</span>
                    </div>
                ),
            },
            {
                id: 'status',
                header: t('gym.feedModeration.status'),
                cell: ({ row: { original } }) => (
                    <>
                        <Tag
                            className={
                                original.status === 'Hidden' ? HIDDEN_CLASS : ''
                            }
                        >
                            {t(
                                `gym.feedModeration.statuses.${original.status}`,
                            )}
                        </Tag>
                        {original.status === 'Hidden' &&
                            original.hiddenReason && (
                                <p className="mt-1 text-xs" dir="auto">
                                    {t(
                                        `gym.feedModeration.hiddenReasons.${original.hiddenReason}`,
                                        { defaultValue: original.hiddenReason },
                                    )}
                                </p>
                            )}
                    </>
                ),
            },
            {
                id: 'posted',
                header: t('gym.feedModeration.posted'),
                cell: ({ row: { original } }) =>
                    formatApiDateTime(original.createdAt),
            },
        ],
        [t],
    )

    const typeOptions = useMemo(
        () => [
            { value: '' as const, label: t('gym.feedModeration.allTypes') },
            ...TYPES.map((value) => ({
                value,
                label: t(`gym.feedModeration.types.${value}`),
            })),
        ],
        [t],
    )
    const statusOptions = useMemo(
        () => [
            { value: '' as const, label: t('gym.feedModeration.allStatuses') },
            ...STATUSES.map((value) => ({
                value,
                label: t(`gym.feedModeration.statuses.${value}`),
            })),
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
                      loadFailed: t('gym.feedModeration.unavailable'),
                  },
              }
            : state,
        columns,
        typeOptions,
        statusOptions,
        ...actions,
    }
}
