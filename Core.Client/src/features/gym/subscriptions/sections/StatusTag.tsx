import { useTranslation } from 'react-i18next'
import Tag from '@/kit/ui/Tag'
import type { SubscriptionStatus } from '@/infrastructure/api/gym/membershipApi'
import type { StatusTagProps } from '../interfaces'

const COLORS: Record<SubscriptionStatus, string> = {
    Active: 'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300',
    Frozen: 'bg-sky-100 text-sky-700 dark:bg-sky-500/20 dark:text-sky-300',
    Expired:
        'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-300',
    Cancelled: 'bg-red-100 text-red-700 dark:bg-red-500/20 dark:text-red-300',
}

const StatusTag = ({ status }: StatusTagProps) => {
    const { t } = useTranslation()
    return (
        <Tag className={COLORS[status]}>
            {t(`gym.members.subscriptionStatus.${status}`)}
        </Tag>
    )
}

export default StatusTag
