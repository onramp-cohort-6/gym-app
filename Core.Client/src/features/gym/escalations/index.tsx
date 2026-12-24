import { useTranslation } from 'react-i18next'
import { PiChatTextDuotone } from 'react-icons/pi'
import ListPage from '@/components/ListPage'
import Button from '@/kit/ui/Button'
import Tooltip from '@/kit/ui/Tooltip'
import useEscalations from './hooks'
import EscalationPanel from './sections/EscalationPanel'
import StatusFilter from './sections/StatusFilter'

/** Questions the gym assistant handed to staff (M11.5): read the conversation, edit the draft, answer or close. */
const Escalations = () => {
    const { t } = useTranslation()
    const { state, columns, statusOptions, opened } = useEscalations()

    return (
        <ListPage
            title={t('gym.escalations.title')}
            state={state}
            columns={columns}
            drawerWidth={560}
            searchable={false}
            filtersSlot={
                <StatusFilter
                    value={state.filters.status}
                    options={statusOptions}
                    onChange={(status) => state.setFilters({ status })}
                />
            }
            rowActions={(row) => (
                <Tooltip title={t('gym.escalations.open')}>
                    <Button
                        size="sm"
                        variant="plain"
                        icon={<PiChatTextDuotone />}
                        aria-label={t('gym.escalations.open')}
                        onClick={() => state.drawer.openEdit(row)}
                    />
                </Tooltip>
            )}
            renderForm={() => <EscalationPanel {...opened} />}
        />
    )
}

export default Escalations
