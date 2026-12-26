import { useState } from 'react'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import useCandidates from './useCandidates'
import useRules from './useRules'
import type { ComebackState, ComebackTab } from '../interfaces'

export default function useComeback(): ComebackState {
    const [tab, setTab] = useState<ComebackTab>('candidates')
    const { unavailable, track } = useUnavailable()
    const rules = useRules(track)
    const candidates = useCandidates(track, rules.state.list.items)

    return { tab, setTab, candidates, rules, unavailable }
}
