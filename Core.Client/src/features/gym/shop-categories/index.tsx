import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Unavailable from '@/features/gym/shared/Unavailable'
import useShopCategories from './hooks'
import CategoryForm from './sections/CategoryForm'

/** The shop's product categories (M6.1). */
const ShopCategories = () => {
    const { t } = useTranslation()
    const { state, columns, unavailable } = useShopCategories()

    if (unavailable) {
        return <Unavailable title={t('gym.shop.categories')} />
    }

    return (
        <ListPage
            title={t('gym.shop.categories')}
            state={state}
            columns={columns}
            renderForm={(context) => <CategoryForm {...context} />}
        />
    )
}

export default ShopCategories
