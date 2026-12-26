import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import type { TestSearchProps } from '../../interfaces'

/** Ask a question and see the passages the assistant would answer from, best match first. */
const TestSearch = ({
    query,
    setQuery,
    hits,
    error,
    isSearching,
    search,
}: TestSearchProps) => {
    const { t } = useTranslation()

    return (
        <Container className="mt-6">
            <AdaptiveCard>
                <h4>{t('gym.knowledge.testTitle')}</h4>
                <p className="mb-4">{t('gym.knowledge.testHint')}</p>
                <form
                    className="flex flex-wrap gap-2"
                    onSubmit={(event) => {
                        event.preventDefault()
                        void search()
                    }}
                >
                    <Input
                        className="max-w-lg"
                        dir="auto"
                        value={query}
                        aria-label={t('gym.knowledge.question')}
                        placeholder={t('gym.knowledge.question')}
                        onChange={(event) => setQuery(event.target.value)}
                    />
                    <Button
                        type="submit"
                        variant="solid"
                        loading={isSearching}
                        disabled={!query.trim()}
                    >
                        {t('gym.knowledge.testRun')}
                    </Button>
                </form>
                <div className="mt-4" aria-live="polite">
                    {error && (
                        <Alert showIcon type="danger">
                            {error}
                        </Alert>
                    )}
                    {hits?.length === 0 && <p>{t('gym.knowledge.noHits')}</p>}
                    {hits && hits.length > 0 && (
                        <ol className="flex flex-col gap-3">
                            {hits.map((hit) => (
                                <li
                                    key={`${hit.documentId}-${hit.chunkIndex}`}
                                    className="rounded-xl border border-gray-200 p-4 dark:border-gray-700"
                                >
                                    <div className="mb-1 flex flex-wrap items-baseline justify-between gap-2">
                                        <span
                                            className="heading-text font-semibold"
                                            dir="auto"
                                        >
                                            {hit.documentTitle}
                                        </span>
                                        <span className="text-xs">
                                            {t('gym.knowledge.hitMeta', {
                                                part: hit.chunkIndex + 1,
                                                score: hit.score.toFixed(2),
                                            })}
                                        </span>
                                    </div>
                                    <p dir="auto">{hit.content}</p>
                                </li>
                            ))}
                        </ol>
                    )}
                </div>
            </AdaptiveCard>
        </Container>
    )
}

export default TestSearch
