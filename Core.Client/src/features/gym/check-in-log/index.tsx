import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Unavailable from '@/features/gym/shared/Unavailable'
import useCheckInLog from './hooks'
import CheckInFilters from './sections/CheckInFilters'
import CorrectionForm from './sections/CorrectionForm'

/** The gym's check-in log with the logged correction (M4.4). */
const CheckInLog = () => {
    const { t } = useTranslation()
    const { state, columns, unavailable, today } = useCheckInLog()

    if (unavailable) return <Unavailable title={t('gym.checkInLog.title')} />

    return (
        <ListPage
            title={t('gym.checkInLog.title')}
            state={state}
            columns={columns}
            searchable={false}
            filtersSlot={
                <CheckInFilters
                    filters={state.filters}
                    onChange={state.setFilters}
                />
            }
            renderForm={(context) => (
                <CorrectionForm {...context} today={today} />
            )}
        />
    )
}

export default CheckInLog
