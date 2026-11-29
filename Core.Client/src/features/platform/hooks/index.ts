import { createElement, useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useAuth } from '@/auth'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { ApiError } from '@/core'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetWorkspaceAssignableRoles,
    apiGetWorkspaces,
} from '@/infrastructure/api/workspaceApi'
import {
    apiGetMfaChannelImpact,
    apiStartSupportSession,
    apiGetMfaChannels,
    apiSetMfaChannel,
    MFA_CHANNEL_WIRE_NAMES,
} from '@/infrastructure/api/platformApi'
import type { MfaChannelState } from '@/infrastructure/api/platformApi'
import useAssistants from './useAssistants'
import useAllowedDomains from './useAllowedDomains'
import useSignInGate from './useSignInGate'
import usePlatformRefresh from './usePlatformRefresh'
import type {
    PendingMfaChannelChange,
    PlatformState,
    SupportOrganisationOption,
    SupportRoleOption,
} from '../interfaces'

const RETIRE_DAYS = 14

const usePlatformState = (): PlatformState => {
    const { t } = useTranslation()
    const [mfaChannels, setMfaChannels] = useState<MfaChannelState[]>([])
    const [isMfaChannelsLoading, setLoading] = useState(true)
    const [pendingMfaChange, setPending] =
        useState<PendingMfaChannelChange | null>(null)
    const [mfaNeedsRetire, setNeedsRetire] = useState<string | null>(null)
    const [isMfaSubmitting, setSubmitting] = useState(false)

    const refreshShared = usePlatformRefresh()
    const assistantsState = useAssistants()
    const domainsState = useAllowedDomains()
    const gateState = useSignInGate()
    const { startSupportSession } = useAuth()
    const [supportOrganisations, setSupportOrganisations] = useState<
        SupportOrganisationOption[]
    >([])
    const [supportRoles, setSupportRoles] = useState<SupportRoleOption[]>([])
    const [supportOrganisationId, setSupportOrganisationId] = useState<
        string | null
    >(null)
    const [supportRoleId, setSupportRoleId] = useState<string | null>(null)
    const [isSupportStarting, setSupportStarting] = useState(false)

    useEffect(() => {
        apiGetWorkspaces()
            .then((res) =>
                setSupportOrganisations(
                    (res.data ?? [])
                        .filter((w) => w.isActive)
                        .map((w) => ({ id: w.id, name: w.name })),
                ),
            )
            .catch(() => undefined)
    }, [])

    const selectSupportOrganisation = async (id: string | null) => {
        setSupportOrganisationId(id)
        setSupportRoleId(null)
        setSupportRoles([])
        if (!id) return
        try {
            const res = await apiGetWorkspaceAssignableRoles(id)
            setSupportRoles(
                (res.data ?? []).map((r) => ({ id: r.id, name: r.name })),
            )
        } catch (err) {
            showApiErrorToast(err, t('platform.support.rolesFailed'))
        }
    }

    const startSupport = async (password: string) => {
        if (!supportOrganisationId || !supportRoleId || !password) return
        setSupportStarting(true)
        try {
            const res = await apiStartSupportSession({
                workspaceId: supportOrganisationId,
                roleId: supportRoleId,
                password,
            })
            if (res.data?.accessToken) startSupportSession(res.data.accessToken)
        } catch (err) {
            showApiErrorToast(err, t('platform.support.startFailed'))
        } finally {
            setSupportStarting(false)
        }
    }

    const load = useCallback(async () => {
        try {
            const res = await apiGetMfaChannels()
            setMfaChannels(res.data ?? [])
        } catch (err) {
            showApiErrorToast(err, t('platform.mfa.loadFailed'))
        } finally {
            setLoading(false)
        }
    }, [t])

    useEffect(() => {
        void load()
    }, [load])

    const openMfaChange = async (state: MfaChannelState, turnOn: boolean) => {
        const value = MFA_CHANNEL_WIRE_NAMES[state.channel]
        if (value === undefined) return
        setNeedsRetire(null)
        setPending({ state, value, turnOn, impact: null })
        if (!turnOn) {
            try {
                const res = await apiGetMfaChannelImpact(value)
                setPending((p) => (p ? { ...p, impact: res.data ?? null } : p))
            } catch {
                /* the impact is advice; the switch itself is still guarded server-side */
            }
        }
    }

    const closeMfaChange = () => setPending(null)

    const submitMfaChange = async (password: string, retireFirst: boolean) => {
        if (!pendingMfaChange || !password) return
        setSubmitting(true)
        try {
            const res = await apiSetMfaChannel(pendingMfaChange.value, {
                enabled: pendingMfaChange.turnOn,
                password,
                retireFirst,
                retireDays: RETIRE_DAYS,
            })
            toast.push(
                createElement(Notification, {
                    title: t(
                        `platform.mfa.result.${res.data?.state ?? 'Disabled'}`,
                    ),
                    type: 'success',
                }),
            )
            setPending(null)
            await load()
            await refreshShared()
        } catch (err) {
            if (err instanceof ApiError && err.code === 'Mfa.LastChannel') {
                setNeedsRetire(err.message)
            } else {
                showApiErrorToast(err, t('platform.mfa.saveFailed'))
            }
        } finally {
            setSubmitting(false)
        }
    }

    return {
        ...assistantsState,
        ...domainsState,
        ...gateState,
        mfaChannels,
        isMfaChannelsLoading,
        pendingMfaChange,
        mfaNeedsRetire,
        isMfaSubmitting,
        retireDays: RETIRE_DAYS,
        openMfaChange,
        closeMfaChange,
        submitMfaChange,
        supportOrganisations,
        supportRoles,
        supportOrganisationId,
        supportRoleId,
        isSupportStarting,
        selectSupportOrganisation,
        selectSupportRole: setSupportRoleId,
        startSupport,
    }
}

export default usePlatformState
