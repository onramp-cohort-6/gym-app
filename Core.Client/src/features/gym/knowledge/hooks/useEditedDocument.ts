import { useCallback, useEffect, useState } from 'react'
import { apiGetKnowledgeDocument } from '@/infrastructure/api/gym/knowledgeApi'
import type {
    KnowledgeDocumentDto,
    KnowledgeDocumentRowDto,
} from '@/infrastructure/api/gym/knowledgeApi'
import type { EditedDocumentState } from '../interfaces'

/** Reads the full document each time the edit drawer opens on a row. */
export default function useEditedDocument(
    row: KnowledgeDocumentRowDto | null,
): EditedDocumentState {
    const [document, setDocument] = useState<KnowledgeDocumentDto | null>(null)
    const [hasFailed, setHasFailed] = useState(false)
    const [attempt, setAttempt] = useState(0)

    useEffect(() => {
        setDocument(null)
        setHasFailed(false)
        if (!row) return
        let isCurrent = true
        apiGetKnowledgeDocument(row.id)
            .then((loaded) => {
                if (isCurrent) setDocument(loaded)
            })
            .catch(() => {
                if (isCurrent) setHasFailed(true)
            })
        return () => {
            isCurrent = false
        }
    }, [row, attempt])

    const retry = useCallback(() => setAttempt((value) => value + 1), [])

    return { document, hasFailed, retry }
}
