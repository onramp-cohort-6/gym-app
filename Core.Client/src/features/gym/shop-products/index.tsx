import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Unavailable from '@/features/gym/shared/Unavailable'
import useShopProducts from './hooks'
import CategoryFilter from './sections/CategoryFilter'
import ProductForm from './sections/ProductForm'

/** The shop's products (M6.1). */
const ShopProducts = () => {
    const { t } = useTranslation()
    const { state, columns, categories, unavailable } = useShopProducts()

    if (unavailable) return <Unavailable title={t('gym.shop.products')} />

    return (
        <ListPage
            title={t('gym.shop.products')}
            state={state}
            columns={columns}
            searchable={false}
            filtersSlot={
                <CategoryFilter
                    value={state.filters.categoryId}
                    categories={categories}
                    onChange={(categoryId) => state.setFilters({ categoryId })}
                />
            }
            renderForm={(context) => (
                <ProductForm {...context} categories={categories} />
            )}
        />
    )
}

export default ShopProducts
