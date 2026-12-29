import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Unavailable from '@/features/gym/shared/Unavailable'
import useJoinRequests from './hooks'
import DecisionDialog from './sections/DecisionDialog'
import StatusFilter from './sections/StatusFilter'

/** People waiting to join the gym: approve or reject (M1.17), block and unblock (M1.23). */
const JoinRequests = () => {
    const { t } = useTranslation()
    const page = useJoinRequests()
    const { state } = page

    if (page.unavailable) {
        return <Unavailable title={t('gym.joinRequests.title')} />
    }

    return (
        <>
            <ListPage
                title={t('gym.joinRequests.title')}
                state={state}
                columns={page.columns}
                rowActions={page.rowActions}
                searchable={false}
                filtersSlot={
                    <StatusFilter
                        value={state.filters.status}
                        onChange={(status) => state.setFilters({ status })}
                    />
                }
                renderForm={() => null}
            />
            <DecisionDialog
                decision={page.decision}
                isConfirmOpen={page.isConfirmOpen}
                isSaving={page.isSaving}
                reason={page.reason}
                setReason={page.setReason}
                close={page.close}
                confirm={page.confirm}
            />
        </>
    )
}

export default JoinRequests
