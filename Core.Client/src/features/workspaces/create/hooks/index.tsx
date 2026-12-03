import { useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast as showErrorToast } from '@/utils/apiErrorToast'
import { tokenProvider } from '@/core'
import {
    apiCreateWorkspace,
    apiSwitchWorkspace,
} from '@/infrastructure/api/workspaceApi'
import type { CreateWorkspaceState } from '../interfaces'

/**
 * Self-service "start a second workspace" flow (Phase 20) — a plain form, then a confirmation
 * step offering to switch into the new workspace right away or come back to it later from the
 * WorkspaceSwitcher. Never auto-switches without the user pressing the button: creating a
 * workspace shouldn't silently move someone out of the one they were just working in.
 */
export default function useCreateWorkspaceState(): CreateWorkspaceState {
    const [name, setName] = useState('')
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [isSwitching, setIsSwitching] = useState(false)
    const [createdWorkspace, setCreatedWorkspace] = useState<{
        id: string
        name: string
    } | null>(null)

    const handleSubmit = async () => {
        if (!name.trim()) return
        setIsSubmitting(true)
        try {
            const res = await apiCreateWorkspace(name.trim())
            if (res.data) {
                setCreatedWorkspace({
                    id: res.data.workspaceId,
                    name: res.data.workspaceName,
                })
                toast.push(
                    <Notification title="Workspace created" type="success" />,
                    { placement: 'top-center' },
                )
            }
        } catch (error) {
            showErrorToast(error, 'Unable to create workspace')
        } finally {
            setIsSubmitting(false)
        }
    }

    const handleSwitchNow = async () => {
        if (!createdWorkspace) return
        setIsSwitching(true)
        try {
            const res = await apiSwitchWorkspace(createdWorkspace.id)
            if (res.data?.accessToken) {
                tokenProvider.setToken(res.data.accessToken)
                window.location.href = '/'
            }
        } catch (error) {
            showErrorToast(error, 'Unable to switch workspace')
            setIsSwitching(false)
        }
    }

    return {
        name,
        setName,
        isSubmitting,
        createdWorkspace,
        isSwitching,
        handleSubmit,
        handleSwitchNow,
    }
}
