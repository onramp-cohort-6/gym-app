import { useMemo } from 'react'
import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { NotImplementedError } from '@/core'
import { apiGetGymMembers } from '@/infrastructure/api/gym/gymAdminApi'
import { showTimestamp } from '../format'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    GymMemberRowDto,
    GymMemberStatus,
} from '@/infrastructure/api/gym/gymAdminApi'
import type { MemberFilters, MembersState } from '../interfaces'

const INITIAL_FILTERS: MemberFilters = { status: 'Active', role: '' }

/** Pending and rejected joins get their own tab (M1.17-D). */
const STATUSES: GymMemberStatus[] = ['Active', 'Left']

/** The seeded gym roles; the server filters by role name. */
const ROLES = ['Admin', 'Manager', 'Coach', 'Front desk', 'Member']

export default function useMembers(): MembersState {
    const { t } = useTranslation()

    const labels = useMemo(
        () => ({
            searchPlaceholder: t('gym.members.search'),
            loadFailed: t('gym.members.loadFailed'),
            retry: t('gym.members.retry'),
        }),
        [t],
    )

    const state = useListPage<GymMemberRowDto, never, MemberFilters>({
        getId: (member) => member.userId,
        getName: (member) => member.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, search, filters }) =>
            apiGetGymMembers({
                page,
                pageSize,
                search,
                status: filters.status,
                role: filters.role || undefined,
            }),
    })

    const columns: ColumnDef<GymMemberRowDto>[] = useMemo(
        () => [
            {
                id: 'member',
                header: t('gym.members.member'),
                cell: ({ row: { original } }) => (
                    <Link
                        to={`/gym/members/${original.userId}`}
                        className="flex items-center gap-2 font-semibold hover:text-primary"
                    >
                        <Avatar
                            size={32}
                            shape="circle"
                            src={original.avatarUrl ?? undefined}
                            alt=""
                        >
                            {original.displayName.charAt(0)}
                        </Avatar>
                        {original.displayName}
                    </Link>
                ),
            },
            {
                id: 'role',
                header: t('gym.members.role'),
                // A role the gym made itself has no translation: its name shows.
                cell: ({ row: { original } }) =>
                    t(`gym.members.roles.${original.roleName}`, {
                        defaultValue: original.roleName,
                    }),
            },
            {
                id: 'points',
                header: t('gym.members.points'),
                cell: ({ row: { original } }) => original.points,
            },
            {
                id: 'lastVisit',
                header: t('gym.members.lastVisit'),
                cell: ({ row: { original } }) =>
                    original.lastVisitAt
                        ? showTimestamp(original.lastVisitAt)
                        : t('gym.members.never'),
            },
            {
                id: 'subscription',
                header: t('gym.members.subscription'),
                cell: ({ row: { original } }) =>
                    original.subscriptionStatus ? (
                        <Tag>
                            {t(
                                `gym.members.subscriptionStatus.${original.subscriptionStatus}`,
                            )}
                        </Tag>
                    ) : (
                        t('gym.members.noSubscription')
                    ),
            },
        ],
        [t],
    )

    const statusOptions = useMemo(
        () =>
            STATUSES.map((value) => ({
                value,
                label: t(`gym.members.status.${value}`),
            })),
        [t],
    )
    const roleOptions = useMemo(
        () => [
            { value: '', label: t('gym.members.allRoles') },
            ...ROLES.map((value) => ({
                value,
                label: t(`gym.members.roles.${value}`),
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
                      loadFailed: t('gym.members.unavailable'),
                  },
              }
            : state,
        columns,
        statusOptions,
        roleOptions,
    }
}
