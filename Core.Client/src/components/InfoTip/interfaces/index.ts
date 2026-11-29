import type { ArrowPlacement } from '@/kit/ui/Tooltip/Arrow'

/** What an info icon explains: a plain description and, where it helps, one concrete example. */
export interface InfoContent {
    description: string
    example?: string
}

export interface InfoTipProps extends InfoContent {
    /** Accessible name of the icon button. */
    label?: string
    placement?: ArrowPlacement
}
