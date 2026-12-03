import dayjs from 'dayjs'
import type { JobsHeaderSectionProps } from '@/features/jobs/sections/JobsHeaderSection/interfaces'

export default function useJobsHeaderSection(props: JobsHeaderSectionProps) {
    return {
        from: props.range.dateFrom
            ? dayjs(props.range.dateFrom).toDate()
            : null,
        to: props.range.dateTo ? dayjs(props.range.dateTo).toDate() : null,
        changeFrom: (date: Date | null) =>
            props.onRangeChange({
                ...props.range,
                dateFrom: date ? dayjs(date).startOf('day').toISOString() : '',
            }),
        changeTo: (date: Date | null) =>
            props.onRangeChange({
                ...props.range,
                dateTo: date ? dayjs(date).endOf('day').toISOString() : '',
            }),
    }
}
