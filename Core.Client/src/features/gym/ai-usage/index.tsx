import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import { ComingSoonBadge } from '@/components/ComingSoon'
import useAiUsage from './hooks'
import UsageRange from './sections/UsageRange'
import UsageTotals from './sections/UsageTotals'

/** What the gym's AI features cost: tokens and cost per day and feature (M11.10). */
const AiUsage = () => {
    const { t } = useTranslation()
    const state = useAiUsage()

    return (
        <Container>
            <div className="flex items-center gap-2 mb-4">
                <h3>{t('gym.aiUsage.title')}</h3>
                {state.isDemo && (
                    <ComingSoonBadge feature="aiUsage" label="Demo data" />
                )}
            </div>
            <UsageTotals totals={state.totals} />
            <AdaptiveCard>
                <div className="mb-4">
                    <UsageRange
                        from={state.from}
                        to={state.to}
                        onChange={state.setRange}
                    />
                </div>
                {state.errorMessage ? (
                    <div className="flex items-center gap-3 text-sm">
                        <span>{state.errorMessage}</span>
                        <Button size="sm" onClick={state.retry}>
                            {t('gym.aiUsage.retry')}
                        </Button>
                    </div>
                ) : (
                    <DataTable
                        columns={state.columns}
                        data={state.rows}
                        loading={state.isLoading}
                        noData={!state.isLoading && state.rows.length === 0}
                    />
                )}
            </AdaptiveCard>
        </Container>
    )
}

export default AiUsage
