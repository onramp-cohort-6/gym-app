import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { apiGetWorkspaces } from '@/infrastructure/api/workspaceApi'
import { apiGetUsers } from '@/infrastructure/api/userApi'
import { useSessionUser } from '@/store/authStore'
import { apiSendNotification } from '@/infrastructure/api/notificationApi'
import { useMePolicy } from '@/hooks/useMePolicy'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { IUser } from '@/domain/interfaces/IUser'
import type { SendNotificationInput } from '@/domain/interfaces/INotification'
import type { NotificationsComposeState } from '../interfaces'

export default function useNotificationsComposeState(): NotificationsComposeState {
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [workspaces, setWorkspaces] = useState<IWorkspace[]>([])
    const [users, setUsers] = useState<IUser[]>([])

    const navigate = useNavigate()
    const policy = useMePolicy()
    const authority = useSessionUser((state) => state.user.authority)
    const gymWorkspaceId = useSessionUser((state) => state.user.workspaceId)

    // Platform admins keep the platform-wide compose. Everyone else is gym
    // staff: they can only reach the members of the session gym.
    const isGymScoped = !(authority ?? []).includes('super_admin')

    const load = useCallback(async () => {
        // Gym staff reach their own gym only: nothing to load (the member
        // picker waits for the real members list).
        if (isGymScoped) return
        const [workspacesRes, usersRes] = await Promise.all([
            apiGetWorkspaces(),
            apiGetUsers(),
        ])
        setWorkspaces(workspacesRes.data ?? [])
        setUsers(usersRes.data ?? [])
    }, [isGymScoped])

    useEffect(() => {
        void load()
    }, [load])

    const handleSubmit = async (data: SendNotificationInput) => {
        setIsSubmitting(true)
        try {
            await apiSendNotification(data)
            navigate('/notifications/sent')
        } finally {
            setIsSubmitting(false)
        }
    }

    return {
        isSubmitting,
        workspaces,
        users,
        isGymScoped,
        gymWorkspaceId: gymWorkspaceId ?? null,
        deliveryChannels: {
            email: policy.isFeatureAvailable('notificationEmailChannel'),
            sms: policy.isFeatureAvailable('notificationSmsChannel'),
            whatsApp: policy.isFeatureAvailable('notificationWhatsAppChannel'),
        },
        handleSubmit,
    }
}
