import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { apiGetWorkspaces } from '@/infrastructure/api/workspaceApi'
import { apiGetUsers } from '@/infrastructure/api/userApi'
import { apiGetGymMembers } from '@/infrastructure/api/gym/gymAdminApi'
import { fetchAllPages } from '@/infrastructure/api/utils/paging'
import { useSessionUser } from '@/store/authStore'
import { apiSendNotification } from '@/infrastructure/api/notificationApi'
import { useMePolicy } from '@/hooks/useMePolicy'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { IUser } from '@/domain/interfaces/IUser'
import type { SendNotificationInput } from '@/domain/interfaces/INotification'
import type {
    ComposeRecipientOption,
    NotificationsComposeState,
} from '../interfaces'

export default function useNotificationsComposeState(): NotificationsComposeState {
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [workspaces, setWorkspaces] = useState<IWorkspace[]>([])
    const [users, setUsers] = useState<IUser[]>([])
    const [gymMembers, setGymMembers] = useState<ComposeRecipientOption[]>([])

    const navigate = useNavigate()
    const policy = useMePolicy()
    const authority = useSessionUser((state) => state.user.authority)
    const gymWorkspaceId = useSessionUser((state) => state.user.workspaceId)

    // Platform admins keep the platform-wide compose. Everyone else is gym
    // staff: they can only reach the members of the session gym.
    const isGymScoped = !(authority ?? []).includes('super_admin')

    const load = useCallback(async () => {
        if (isGymScoped) {
            const members = await fetchAllPages((page) =>
                apiGetGymMembers({ page, pageSize: 100, status: 'Active' }),
            )
            setGymMembers(
                members.map((m) => ({ value: m.userId, label: m.displayName })),
            )
            return
        }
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
        gymMembers,
        deliveryChannels: {
            email: policy.isFeatureAvailable('notificationEmailChannel'),
            sms: policy.isFeatureAvailable('notificationSmsChannel'),
            whatsApp: policy.isFeatureAvailable('notificationWhatsAppChannel'),
        },
        handleSubmit,
    }
}
