import type { ReactNode } from 'react'
import type { JobsKpis } from '@/features/jobs/interfaces'

export interface JobsKpiSectionProps {
    kpis: JobsKpis
}

export interface JobsWidgetProps {
    title: string
    value: ReactNode
    caption: string
    icon: ReactNode
    iconClass: string
}
