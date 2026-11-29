import Card from '@/kit/ui/Card'
import classNames from '@/kit/utils/classNames'
import type { ReactNode } from 'react'

export interface PlatformCardProps {
    icon: ReactNode
    title: string
    description: string
    /** A status badge (for example a Tag) shown at the top right of the card. */
    badge?: ReactNode
    /** 'danger' draws the card with a red border and a red icon: irreversible or emergency actions. */
    tone?: 'default' | 'danger'
    className?: string
    children: ReactNode
}

/** Consistent card for every platform section: icon, title, one-line explanation, status badge, then the body. */
const PlatformCard = ({
    icon,
    title,
    description,
    badge,
    tone = 'default',
    className,
    children,
}: PlatformCardProps) => (
    <Card
        className={classNames(
            tone === 'danger' && 'border-red-300 dark:border-red-500/50',
            className,
        )}
    >
        <div className="mb-4 flex items-start gap-3">
            <span
                className={classNames(
                    'flex h-10 w-10 shrink-0 items-center justify-center rounded-xl text-xl',
                    tone === 'danger'
                        ? 'bg-red-100 text-red-600 dark:bg-red-500/20 dark:text-red-300'
                        : 'bg-primary/10 text-primary',
                )}
            >
                {icon}
            </span>
            <div className="min-w-0 flex-1">
                <h5 className="leading-tight">{title}</h5>
                <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">
                    {description}
                </p>
            </div>
            {badge && <div className="shrink-0">{badge}</div>}
        </div>
        {children}
    </Card>
)

export default PlatformCard
