import { useCallback, useRef, useState } from 'react'
import { apiGetChallengeStandings } from '@/infrastructure/api/gym/challengeApi'
import type {
    ChallengeListItemDto,
    ChallengeStandingDto,
} from '@/infrastructure/api/gym/challengeApi'
import type { StandingsState } from '../interfaces'

/** The standings of one challenge at a time, a cursor page after another. */
export default function useStandings(): StandingsState {
    const [challenge, setChallenge] = useState<ChallengeListItemDto | null>(
        null,
    )
    const [isOpen, setIsOpen] = useState(false)
    const [rows, setRows] = useState<ChallengeStandingDto[]>([])
    const [cursor, setCursor] = useState<string | null>(null)
    const [isLoading, setIsLoading] = useState(false)
    const [loadFailed, setLoadFailed] = useState(false)
    // Answers for a challenge that is no longer shown are dropped.
    const requestId = useRef(0)

    const load = useCallback(async (id: string, from: string | null) => {
        const request = ++requestId.current
        setIsLoading(true)
        setLoadFailed(false)
        try {
            const page = await apiGetChallengeStandings(id, {
                cursor: from ?? undefined,
            })
            if (request !== requestId.current) return
            setRows((current) =>
                from ? [...current, ...page.items] : page.items,
            )
            setCursor(page.nextCursor)
        } catch {
            if (request === requestId.current) setLoadFailed(true)
        } finally {
            if (request === requestId.current) setIsLoading(false)
        }
    }, [])

    const open = useCallback(
        (next: ChallengeListItemDto) => {
            setChallenge(next)
            setRows([])
            setCursor(null)
            setIsOpen(true)
            void load(next.id, null)
        },
        [load],
    )

    return {
        challenge,
        isOpen,
        rows,
        isLoading,
        loadFailed,
        hasMore: cursor !== null,
        open,
        close: () => setIsOpen(false),
        loadMore: () => {
            if (challenge && !isLoading) void load(challenge.id, cursor)
        },
    }
}
