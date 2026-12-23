import { useCallback, useEffect, useState } from 'react'
import { useParams } from 'react-router'
import { NotFoundError, NotImplementedError } from '@/core'
import { apiGetGymMember } from '@/infrastructure/api/gym/gymAdminApi'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'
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
    const [currency, setCurrency] = useState<string | null>(null)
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

    useEffect(() => {
        let cancelled = false
        apiGetMyWorkspaces()
            .then((res) => {
                const current = res.data?.find((w) => w.isCurrent)
                if (!cancelled) setCurrency(current?.currency ?? null)
            })
            // Amounts then show without a currency.
            .catch(() => undefined)
        return () => {
            cancelled = true
        }
    }, [])

    const reload = useCallback(() => setVersion((v) => v + 1), [])

    return { status, member, currency, reload }
}
