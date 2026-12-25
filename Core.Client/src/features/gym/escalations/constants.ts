import type { EscalationStatus } from '@/infrastructure/api/gym/assistantEscalationApi'

export const STATUS_CLASS: Record<EscalationStatus, string> = {
    Open: 'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-300',
    Answered:
        'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300',
    Closed: '',
}

export const STATUSES = Object.keys(STATUS_CLASS) as EscalationStatus[]
