import { createElement, useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { ForbiddenError, NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import {
    apiGetGymSettings,
    apiUpdateGymSettings,
} from '@/infrastructure/api/gym/gymAdminApi'
import { apiGetMyWorkspaceSettings } from '@/infrastructure/api/workspaceApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { gymSettingsSchema, toFormValues, toRequest } from './schema'
import type {
    GymSettingsFormValues,
    GymSettingsState,
    GymSettingsStatus,
} from '../interfaces'

const statusOf = (error: unknown): GymSettingsStatus => {
    if (error instanceof ForbiddenError) return 'forbidden'
    if (error instanceof NotImplementedError) return 'unavailable'
    return 'error'
}

export default function useGymSettings(): GymSettingsState {
    const { t } = useTranslation()
    const [status, setStatus] = useState<GymSettingsStatus>('loading')
    const [workspaceId, setWorkspaceId] = useState('')
    const [isSaving, setIsSaving] = useState(false)
    const [version, setVersion] = useState(0)
    const resolver = useMemo(() => zodResolver(gymSettingsSchema(t)), [t])
    const form = useForm<GymSettingsFormValues>({ resolver })
    const { reset, handleSubmit } = form

    useEffect(() => {
        let cancelled = false
        const load = async () => {
            setStatus('loading')
            try {
                // Read first: this route already refuses anyone who is not a
                // gym admin, which the gym settings stub does not do yet.
                const workspace = await apiGetMyWorkspaceSettings()
                const settings = await apiGetGymSettings()
                if (cancelled) return
                setWorkspaceId(workspace.data?.workspaceId ?? '')
                reset(toFormValues(settings))
                setStatus('ready')
            } catch (error) {
                if (!cancelled) setStatus(statusOf(error))
            }
        }
        void load()
        return () => {
            cancelled = true
        }
    }, [version, reset])

    const reload = useCallback(() => setVersion((v) => v + 1), [])

    const save = handleSubmit(async (values) => {
        setIsSaving(true)
        try {
            reset(toFormValues(await apiUpdateGymSettings(toRequest(values))))
            toast.push(
                createElement(Notification, {
                    title: t('gym.settings.saved'),
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
        } catch (error) {
            showApiErrorToast(error, t('gym.settings.saveFailed'))
        } finally {
            setIsSaving(false)
        }
    })

    return {
        status,
        workspaceId,
        form,
        isSaving,
        reload,
        save: () => void save(),
    }
}
