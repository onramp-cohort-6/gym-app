import useUnavailable from '@/features/gym/shared/useUnavailable'
import useRules from './useRules'
import type { ComebackState } from '../interfaces'

export default function useComeback(): ComebackState {
    const { unavailable, track } = useUnavailable()
    const rules = useRules(track)

    return { rules, unavailable }
}
