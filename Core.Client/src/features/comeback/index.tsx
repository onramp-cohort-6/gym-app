import { useTranslation } from 'react-i18next'
import Unavailable from '@/features/gym/shared/Unavailable'
import useComeback from './hooks'
import Rules from './sections/Rules'

/** M10 Comeback: the rules that find the members who stopped coming. */
const Comeback = () => {
    const { t } = useTranslation()
    const { rules, unavailable } = useComeback()

    if (unavailable) return <Unavailable title={t('comeback.title')} />

    return <Rules rules={rules} />
}

export default Comeback
