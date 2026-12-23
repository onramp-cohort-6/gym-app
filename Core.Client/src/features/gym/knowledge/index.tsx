import { useTranslation } from 'react-i18next'
import { PiArrowsClockwiseDuotone } from 'react-icons/pi'
import ListPage from '@/components/ListPage'
import Button from '@/kit/ui/Button'
import Tooltip from '@/kit/ui/Tooltip'
import useKnowledge from './hooks'
import DocumentForm from './sections/DocumentForm'
import StatusFilter from './sections/StatusFilter'
import TestSearch from './sections/TestSearch'

/** What the gym assistant answers from (M11.2): the documents, their indexing status and a test search. */
const Knowledge = () => {
    const { t } = useTranslation()
    const {
        state,
        columns,
        statusOptions,
        edited,
        reindexingId,
        reindex,
        testSearch,
    } = useKnowledge()

    return (
        <>
            <ListPage
                title={t('gym.knowledge.title')}
                state={state}
                columns={columns}
                drawerWidth={560}
                filtersSlot={
                    <StatusFilter
                        value={state.filters.status}
                        options={statusOptions}
                        onChange={(status) => state.setFilters({ status })}
                    />
                }
                rowActions={(row) => (
                    <Tooltip title={t('gym.knowledge.reindex')}>
                        <Button
                            size="sm"
                            variant="plain"
                            icon={<PiArrowsClockwiseDuotone />}
                            aria-label={t('gym.knowledge.reindex')}
                            loading={reindexingId === row.id}
                            disabled={
                                row.status === 'Indexing' ||
                                reindexingId !== null
                            }
                            onClick={() => void reindex(row)}
                        />
                    </Tooltip>
                )}
                renderForm={(context) => (
                    <DocumentForm {...context} edited={edited} />
                )}
            />
            <TestSearch {...testSearch} />
        </>
    )
}

export default Knowledge
