import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Container from '@/kit/shared/Container'
import Unavailable from '@/features/gym/shared/Unavailable'
import usePointRules from './hooks'
import RulesCard from './sections/RulesCard'
import WindowForm from './sections/WindowForm'

/** Point rules and double-points windows (M4.9). */
const PointRules = () => {
    const { t } = useTranslation()
    const { rules, windows, columns, unavailable } = usePointRules()

    if (unavailable) return <Unavailable title={t('gym.points.title')} />

    return (
        <>
            <Container className="mb-6">
                <h3 className="mb-4">{t('gym.points.title')}</h3>
                <RulesCard rules={rules} />
            </Container>
            <ListPage
                title={t('gym.points.windowsTitle')}
                state={windows}
                columns={columns}
                searchable={false}
                renderForm={(context) => <WindowForm {...context} />}
            />
        </>
    )
}

export default PointRules
