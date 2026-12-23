import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Container from '@/kit/shared/Container'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import useAvailabilityPage from './hooks'
import CoachPicker from './sections/CoachPicker'
import TimeOffForm from './sections/TimeOffForm'
import WeeklyGrid from './sections/WeeklyGrid'

/** A coach's weekly hours and time off (M3.3-D). */
const Availability = () => {
    const { t } = useTranslation()
    const page = useAvailabilityPage()

    return (
        <Container>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
                <h3>{t('availability.title')}</h3>
                {page.canPickCoach && (
                    <CoachPicker
                        coaches={page.coaches}
                        value={page.coachId}
                        loading={page.coachesLoading}
                        // Switching coach would throw away unsaved hours.
                        disabled={page.weekly.isDirty || page.weekly.isSaving}
                        onChange={page.selectCoach}
                    />
                )}
            </div>
            {page.coachesFailed ? (
                <Alert
                    showIcon
                    type="danger"
                    title={t('availability.coachesLoadFailed')}
                >
                    <Button size="sm" onClick={page.reloadCoaches}>
                        {t('availability.retry')}
                    </Button>
                </Alert>
            ) : !page.coachId ? (
                !page.coachesLoading && <p>{t('availability.noCoaches')}</p>
            ) : (
                <div className="flex flex-col gap-4">
                    <WeeklyGrid weekly={page.weekly} />
                    <ListPage
                        title={t('availability.timeOff')}
                        state={page.timeOff}
                        columns={page.timeOffColumns}
                        searchable={false}
                        renderForm={({ isSubmitting, onSubmit, onCancel }) => (
                            <TimeOffForm
                                isSubmitting={isSubmitting}
                                onSubmit={onSubmit}
                                onCancel={onCancel}
                            />
                        )}
                    />
                </div>
            )}
        </Container>
    )
}

export default Availability
