import { useCallback, useEffect, useState } from 'react'
import { useParams } from 'react-router'
import { NotFoundError, NotImplementedError } from '@/core'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import { useMePolicy } from '@/hooks/useMePolicy'
import { apiGetGymMember } from '@/infrastructure/api/gym/gymAdminApi'
import useGymCurrency from '@/features/gym/shared/useGymCurrency'
import type { GymMemberDetailDto } from '@/infrastructure/api/gym/gymAdminApi'
import type { MemberDetailsState, MemberDetailsStatus } from '../interfaces'

const statusOf = (error: unknown): MemberDetailsStatus => {
    if (error instanceof NotFoundError) return 'notFound'
    if (error instanceof NotImplementedError) return 'unavailable'
    return 'error'
}

export default function useMemberDetails(): MemberDetailsState {
    const { userId = '' } = useParams<{ userId: string }>()
    const [status, setStatus] = useState<MemberDetailsStatus>('loading')
    const [member, setMember] = useState<GymMemberDetailDto | null>(null)
    const currency = useGymCurrency()
    const { isFeatureEnabled } = useMePolicy()
    const showSubscription = isFeatureEnabled(FEATURE_KEYS.gymMemberships)
    const showDues = isFeatureEnabled(FEATURE_KEYS.gymAccounting)
    const [version, setVersion] = useState(0)

    useEffect(() => {
        let cancelled = false
        setStatus('loading')
        apiGetGymMember(userId)
            .then((data) => {
                if (cancelled) return
                setMember(data)
                setStatus('ready')
            })
            .catch((error) => !cancelled && setStatus(statusOf(error)))
        return () => {
            cancelled = true
        }
    }, [userId, version])

    const reload = useCallback(() => setVersion((v) => v + 1), [])

    return { status, member, currency, showSubscription, showDues, reload }
}
