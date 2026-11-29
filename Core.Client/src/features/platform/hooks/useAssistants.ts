import { createElement, useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiCreateAssistant,
    apiGetAssistants,
    apiSetAssistantGrants,
} from '@/infrastructure/api/platformApi'
import type { AssistantSummary } from '@/infrastructure/api/platformApi'
import { apiGetWorkspaceAssignableRoles } from '@/infrastructure/api/workspaceApi'
import type {
    AssistantsState,
    NewAssistantForm,
    SupportRoleOption,
} from '../interfaces'

const notify = (title: string) =>
    toast.push(createElement(Notification, { title, type: 'success' }))

/** Support users (assistants): list, create, and replace their (organisation, role) grants. */
const useAssistants = (): AssistantsState => {
    const { t } = useTranslation()
    const [assistants, setAssistants] = useState<AssistantSummary[]>([])
    const [isLoading, setLoading] = useState(true)
    const [isSaving, setSaving] = useState(false)
    const [grantRoles, setGrantRoles] = useState<SupportRoleOption[]>([])

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetAssistants()
            setAssistants(res.data ?? [])
        } catch (err) {
            showApiErrorToast(err, t('platform.assistants.loadFailed'))
        } finally {
            setLoading(false)
        }
    }, [t])

    useEffect(() => {
        void load()
    }, [load])

    const create = async (form: NewAssistantForm) => {
        setSaving(true)
        try {
            await apiCreateAssistant({
                email: form.email || undefined,
                username: form.username || undefined,
                password: form.password,
                firstName: form.firstName || undefined,
                lastName: form.lastName || undefined,
            })
            notify(t('platform.assistants.created'))
            await load()
            return true
        } catch (err) {
            showApiErrorToast(err, t('platform.assistants.createFailed'))
            return false
        } finally {
            setSaving(false)
        }
    }

    const loadRolesFor = async (workspaceId: string | null) => {
        setGrantRoles([])
        if (!workspaceId) return
        try {
            const res = await apiGetWorkspaceAssignableRoles(workspaceId)
            setGrantRoles(
                (res.data ?? []).map((r) => ({ id: r.id, name: r.name })),
            )
        } catch (err) {
            showApiErrorToast(err, t('platform.support.rolesFailed'))
        }
    }

    const saveGrants = async (
        userId: string,
        grants: { workspaceId: string; roleId: string }[],
    ) => {
        setSaving(true)
        try {
            await apiSetAssistantGrants(userId, grants)
            notify(t('platform.assistants.grantsSaved'))
            await load()
        } catch (err) {
            showApiErrorToast(err, t('platform.assistants.grantsFailed'))
        } finally {
            setSaving(false)
        }
    }

    return {
        assistants,
        isAssistantsLoading: isLoading,
        isAssistantsSaving: isSaving,
        grantRoles,
        createAssistant: create,
        loadGrantRoles: loadRolesFor,
        saveAssistantGrants: saveGrants,
    }
}

export default useAssistants
