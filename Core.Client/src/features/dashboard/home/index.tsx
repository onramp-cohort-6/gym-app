import { useTranslation } from 'react-i18next'
import Container from '@/kit/shared/Container'
import Loading from '@/kit/shared/Loading'
import Button from '@/kit/ui/Button'
import Unavailable from '@/features/gym/shared/Unavailable'
import useDashboardHome from './hooks'
import Tiles from './sections/Tiles'

/** The staff landing page: what happens in the gym today (M1.12). */
const DashboardHome = () => {
    const { t } = useTranslation()
    const state = useDashboardHome()
    const title = t('nav.dashboard')

    if (state.unavailable) return <Unavailable title={title} />

    return (
        <Container>
            <h3 className="mb-4">{title}</h3>
            <Loading loading={state.isLoading}>
                {state.errorMessage ? (
                    <div className="flex items-center gap-3 text-sm">
                        <span>{state.errorMessage}</span>
                        <Button size="sm" onClick={state.retry}>
                            {t('gym.dashboard.retry')}
                        </Button>
                    </div>
                ) : (
                    <Tiles tiles={state.tiles} />
                )}
            </Loading>
        </Container>
    )
}

export default DashboardHome
