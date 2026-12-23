import { useEffect } from 'react'
import { apiGetKnowledgeDocument } from '@/infrastructure/api/gym/knowledgeApi'
import type { KnowledgeDocumentRowDto } from '@/infrastructure/api/gym/knowledgeApi'

const CHECK_EVERY_MS = 15_000

/**
 * While a listed document is being indexed, asks for its status now and then and calls `onFinished` once one is
 * done. Only the indexing documents are read, so the table does not reload while nothing changed.
 */
export default function useIndexingWatch(
    rows: KnowledgeDocumentRowDto[],
    onFinished: () => void,
): void {
    const indexingIds = rows
        .filter((row) => row.status === 'Indexing')
        .map((row) => row.id)
        .join(',')

    useEffect(() => {
        if (!indexingIds) return
        let isCurrent = true
        const timer = setInterval(async () => {
            if (document.hidden) return
            const checks = await Promise.allSettled(
                indexingIds.split(',').map(apiGetKnowledgeDocument),
            )
            // A failed check says nothing about the document: the next one tries again.
            const isAnyFinished = checks.some(
                (check) =>
                    check.status === 'fulfilled' &&
                    check.value.status !== 'Indexing',
            )
            if (isCurrent && isAnyFinished) onFinished()
        }, CHECK_EVERY_MS)
        return () => {
            isCurrent = false
            clearInterval(timer)
        }
    }, [indexingIds, onFinished])
}
