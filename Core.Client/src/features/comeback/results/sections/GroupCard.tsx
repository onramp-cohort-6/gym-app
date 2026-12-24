import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { GroupCardProps } from '../interfaces'

const COUNTS = ['total', 'returned', 'stillTracking'] as const

const GroupCard = ({ title, result }: GroupCardProps) => {
    const { t, i18n } = useTranslation()
    const percent = new Intl.NumberFormat(i18n.language, {
        style: 'percent',
        maximumFractionDigits: 1,
    })

    return (
        <AdaptiveCard>
            <h5 className="mb-3">{title}</h5>
            <div className="text-sm">{t('comeback.results.returnRate')}</div>
            {/* With nobody in the group there is no rate to show, not a rate of zero. */}
            <div className="text-3xl font-bold heading-text mb-4">
                {result.total ? percent.format(result.returnRate) : '—'}
            </div>
            <dl className="flex flex-col gap-2">
                {COUNTS.map((key) => (
                    <div key={key} className="flex justify-between gap-4">
                        <dt>{t(`comeback.results.${key}`)}</dt>
                        <dd className="font-semibold heading-text">
                            {result[key]}
                        </dd>
                    </div>
                ))}
            </dl>
        </AdaptiveCard>
    )
}

export default GroupCard
