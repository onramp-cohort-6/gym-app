import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import { money } from '../format'
import type { UsageTotalsProps } from '../interfaces'

const UsageTotals = ({ totals }: UsageTotalsProps) => {
    const { t } = useTranslation()
    const tiles = [
        {
            label: t('gym.aiUsage.totalRequests'),
            value: totals.requests.toLocaleString(),
        },
        {
            label: t('gym.aiUsage.totalTokens'),
            value: totals.tokens.toLocaleString(),
        },
        { label: t('gym.aiUsage.totalCost'), value: money(totals.costUsd) },
    ]
    return (
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3 mb-4">
            {tiles.map((tile) => (
                <AdaptiveCard key={tile.label}>
                    <p className="text-sm text-gray-500">{tile.label}</p>
                    <h4 className="mt-1">{tile.value}</h4>
                </AdaptiveCard>
            ))}
        </div>
    )
}

export default UsageTotals
