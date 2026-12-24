import { useTranslation } from 'react-i18next'
import Container from '@/kit/shared/Container'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Unavailable from '@/features/gym/shared/Unavailable'
import useComebackResults from './hooks'
import GroupCard from './sections/GroupCard'
import ResultsFilters from './sections/ResultsFilters'

/** M10 Comeback results: the members who got the message against those who were held out. */
const ComebackResults = () => {
    const { t } = useTranslation()
    const state = useComebackResults()
    const { results } = state

    if (state.unavailable) {
        return <Unavailable title={t('comeback.results.title')} />
    }

    return (
        <Container>
            <h3 className="mb-2">{t('comeback.results.title')}</h3>
            <p className="mb-4">{t('comeback.results.hint')}</p>
            <ResultsFilters
                filters={state.filters}
                ruleOptions={state.ruleOptions}
                badRange={state.badRange}
                onChange={state.setFilters}
            />
            {state.badRange ? (
                <Alert showIcon type="warning">
                    {t('comeback.results.badRange')}
                </Alert>
            ) : state.isLoading ? (
                <Spinner size={32} />
            ) : state.hasFailed || !results ? (
                <Alert
                    showIcon
                    type="danger"
                    title={t('comeback.results.loadFailed')}
                >
                    <Button size="sm" onClick={state.retry}>
                        {t('comeback.retry')}
                    </Button>
                </Alert>
            ) : (
                <div className="grid gap-4 md:grid-cols-2">
                    <GroupCard
                        title={t('comeback.groups.Treatment')}
                        result={results.treatment}
                    />
                    <GroupCard
                        title={t('comeback.groups.Holdout')}
                        result={results.holdout}
                    />
                </div>
            )}
        </Container>
    )
}

export default ComebackResults
