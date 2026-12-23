import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import {
    apiCreateShopItem,
    apiGetShopCategories,
    apiGetShopItems,
    apiUpdateShopItem,
} from '@/infrastructure/api/gym/shopApi'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    SaveShopItemRequest,
    ShopCategoryDto,
    ShopItemRowDto,
} from '@/infrastructure/api/gym/shopApi'
import type { ProductFilters, ShopProductsState } from '../interfaces'

const INITIAL_FILTERS: ProductFilters = { categoryId: '' }

export default function useShopProducts(): ShopProductsState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const [categories, setCategories] = useState<ShopCategoryDto[]>([])

    useEffect(() => {
        let cancelled = false
        // A failure leaves the filter and the category field empty; the list reports its own problem.
        apiGetShopCategories()
            .then((all) => !cancelled && setCategories(all))
            .catch(() => undefined)
        return () => {
            cancelled = true
        }
    }, [])

    const labels = useMemo(
        () => ({
            add: t('gym.shop.addProduct'),
            edit: t('gym.shop.edit'),
            createTitle: t('gym.shop.addProduct'),
            editTitle: t('gym.shop.editProduct'),
            created: t('gym.shop.productCreated'),
            updated: t('gym.shop.productUpdated'),
            saveFailed: t('gym.shop.saveFailed'),
            loadFailed: t('gym.shop.listLoadFailed'),
            retry: t('gym.shop.retry'),
        }),
        [t],
    )

    const state = useListPage<
        ShopItemRowDto,
        SaveShopItemRequest,
        ProductFilters
    >({
        getId: (item) => item.id,
        getName: (item) => item.name,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            track(
                apiGetShopItems({
                    page,
                    pageSize,
                    categoryId: filters.categoryId || undefined,
                }),
            ),
        create: (values) => apiCreateShopItem(values),
        update: (item, values) => apiUpdateShopItem(item.id, values),
    })

    const columns: ColumnDef<ShopItemRowDto>[] = useMemo(
        () => [
            {
                id: 'name',
                header: t('gym.shop.name'),
                cell: ({ row }) => (
                    <div className="flex items-center gap-2">
                        <Avatar
                            shape="square"
                            src={row.original.photoUrl ?? undefined}
                        />
                        <span className="font-medium">{row.original.name}</span>
                    </div>
                ),
            },
            {
                id: 'category',
                header: t('gym.shop.category'),
                cell: ({ row }) =>
                    categories.find((c) => c.id === row.original.categoryId)
                        ?.name ?? '—',
            },
            {
                id: 'price',
                header: t('gym.shop.price'),
                cell: ({ row }) => row.original.price,
            },
            {
                id: 'pointsPrice',
                header: t('gym.shop.pointsPrice'),
                cell: ({ row }) => row.original.pointsPrice ?? '—',
            },
            {
                id: 'stock',
                header: t('gym.shop.stock'),
                cell: ({ row }) =>
                    t(
                        row.original.isInStock
                            ? 'gym.shop.inStock'
                            : 'gym.shop.outOfStock',
                    ),
            },
            {
                id: 'status',
                header: t('gym.shop.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(
                            row.original.isActive
                                ? 'gym.shop.on'
                                : 'gym.shop.off',
                        )}
                    </Tag>
                ),
            },
        ],
        [t, categories],
    )

    return { state, columns, categories, unavailable }
}
