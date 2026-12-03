import type { CronScheduleType } from '@/features/jobs/JobDetail/sections/CronBuilderDialog/hooks/cronExpression'

export interface CronBuilderDialogProps {
    isOpen: boolean
    expression: string
    saving: boolean
    error: string
    onClose: () => void
    onUse: (expression: string) => void
}

export interface CronTypeOption {
    value: CronScheduleType
    label: string
}

export interface CronWeekdayOption {
    value: string
    label: string
}

export interface CronDayOption {
    value: string
    label: string
}
