import { useCallback, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NotImplementedError } from '@/core'
import { apiSearchKnowledge } from '@/infrastructure/api/gym/knowledgeApi'
import type { KnowledgeSearchHitDto } from '@/infrastructure/api/gym/knowledgeApi'
import type { TestSearchState } from '../interfaces'

/** Asks the knowledge base a question, to see which passages the assistant would find. */
export default function useTestSearch(): TestSearchState {
    const { t } = useTranslation()
    const [query, setQuery] = useState('')
    const [hits, setHits] = useState<KnowledgeSearchHitDto[] | null>(null)
    const [error, setError] = useState<string | null>(null)
    const [isSearching, setIsSearching] = useState(false)

    const search = useCallback(async () => {
        const text = query.trim()
        if (!text || isSearching) return
        setIsSearching(true)
        setError(null)
        try {
            setHits(await apiSearchKnowledge(text))
        } catch (caught) {
            setHits(null)
            setError(
                caught instanceof NotImplementedError
                    ? t('gym.knowledge.unavailable')
                    : t('gym.knowledge.searchFailed'),
            )
        } finally {
            setIsSearching(false)
        }
    }, [query, isSearching, t])

    return { query, setQuery, hits, error, isSearching, search }
}
