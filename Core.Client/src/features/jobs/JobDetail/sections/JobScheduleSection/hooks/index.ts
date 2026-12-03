import { useTranslation } from 'react-i18next'
import type { JobScheduleSectionProps } from '@/features/jobs/JobDetail/sections/JobScheduleSection/interfaces'

export default function useJobScheduleSection(props: JobScheduleSectionProps) {
    const { t } = useTranslation()
    const expression = props.pendingCron ?? props.job.cronExpression
    return {
        expression,
        mappedError: mapScheduleError(props.scheduleError, t),
    }
}

function mapScheduleError(message: string, t: (key: string) => string): string {
    if (!message) return ''
    if (message.includes('Jobs.InvalidCron'))
        return t('jobs.schedule.invalidCron')
    if (message.includes('Jobs.CronTooFrequent'))
        return t('jobs.schedule.cronTooFrequent')
    if (message.includes('Jobs.InvalidTimeZone'))
        return t('jobs.schedule.invalidTimeZone')
    if (message.includes('Jobs.InvalidRetention'))
        return t('jobs.schedule.invalidRetention')
    return message
}
