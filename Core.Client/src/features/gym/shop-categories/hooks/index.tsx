import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import Tag from '@/kit/ui/Tag'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import {
    apiCreateShopCategory,
    apiGetShopCategories,
    apiUpdateShopCategory,
} from '@/infrastructure/api/gym/shopApi'
import type { ColumnDef } from '@tanstack/react-table'
import type { ShopCategoryDto } from '@/infrastructure/api/gym/shopApi'
import type { CategoryValues, ShopCategoriesState } from '../interfaces'

export default function useShopCategories(): ShopCategoriesState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()

    const labels = useMemo(
        () => ({
            add: t('gym.shop.addCategory'),
            edit: t('gym.shop.edit'),
            cancel: t('gym.shop.cancel'),
            save: t('gym.shop.save'),
            searchPlaceholder: t('gym.shop.searchCategories'),
            createTitle: t('gym.shop.addCategory'),
            editTitle: t('gym.shop.editCategory'),
            created: t('gym.shop.categoryCreated'),
            updated: t('gym.shop.categoryUpdated'),
            saveFailed: t('gym.shop.saveFailed'),
            loadFailed: t('gym.shop.listLoadFailed'),
            retry: t('gym.shop.retry'),
        }),
        [t],
    )

    const state = useListPage<ShopCategoryDto, CategoryValues>({
        getId: (category) => category.id,
        getName: (category) => category.name,
        labels,
        // The endpoint returns every category at once, so search and paging happen here.
        fetchPage: async ({ page = 1, pageSize = 20, search }) => {
            const all = await track(apiGetShopCategories())
            const term = search?.trim().toLowerCase() ?? ''
            const matching = all
                .filter((c) => c.name.toLowerCase().includes(term))
                .sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0))
            const start = (page - 1) * pageSize
            return {
                items: matching.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: matching.length,
                totalPages: Math.ceil(matching.length / pageSize),
            }
        },
        create: ({ name, sortOrder }) =>
            apiCreateShopCategory({ name, sortOrder }),
        update: (category, values) =>
            apiUpdateShopCategory(category.id, values),
    })

    const columns: ColumnDef<ShopCategoryDto>[] = useMemo(
        () => [
            {
                id: 'name',
                header: t('gym.shop.name'),
                cell: ({ row }) => row.original.name,
            },
            {
                id: 'sortOrder',
                header: t('gym.shop.sortOrder'),
                cell: ({ row }) => row.original.sortOrder,
            },
            {
                id: 'status',
                header: t('gym.shop.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(
                            row.original.isActive === false
                                ? 'gym.shop.off'
                                : 'gym.shop.on',
                        )}
                    </Tag>
                ),
            },
        ],
        [t],
    )

    return { state, columns, unavailable }
}
