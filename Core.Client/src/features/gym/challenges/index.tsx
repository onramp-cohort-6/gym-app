import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Unavailable from '@/features/gym/shared/Unavailable'
import useChallenges from './hooks'
import ChallengeForm from './sections/ChallengeForm'
import StandingsDrawer from './sections/StandingsDrawer'
import StatusFilter from './sections/StatusFilter'

/** The gym's challenges: create, edit, publish and their standings (M5.1). */
const Challenges = () => {
    const { t } = useTranslation()
    const { state, columns, rowActions, publish, standings, unavailable } =
        useChallenges()

    if (unavailable) return <Unavailable title={t('gym.challenges.title')} />

    return (
        <>
            <ListPage
                title={t('gym.challenges.title')}
                state={state}
                columns={columns}
                rowActions={rowActions}
                filtersSlot={
                    <StatusFilter
                        value={state.filters.status}
                        onChange={(status) => state.setFilters({ status })}
                    />
                }
                renderForm={(context) => <ChallengeForm {...context} />}
            />
            <StandingsDrawer standings={standings} />
            <ConfirmDialog
                isOpen={publish.isOpen}
                type="warning"
                title={t('gym.challenges.publishTitle')}
                confirmText={t('gym.challenges.publish')}
                cancelText={t('gym.challenges.cancel')}
                confirmButtonProps={{
                    loading: publish.isSaving,
                    disabled: publish.isSaving,
                }}
                cancelButtonProps={{ disabled: publish.isSaving }}
                onClose={publish.close}
                onCancel={publish.close}
                onConfirm={publish.confirm}
            >
                <p>
                    {t('gym.challenges.publishMessage', {
                        name: publish.challenge?.title,
                    })}
                </p>
            </ConfirmDialog>
        </>
    )
}

export default Challenges
