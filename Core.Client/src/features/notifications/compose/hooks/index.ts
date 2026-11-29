import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { apiGetWorkspaces } from '@/infrastructure/api/workspaceApi'
import { apiGetUsers } from '@/infrastructure/api/userApi'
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

    const load = useCallback(async () => {
        const [workspacesRes, usersRes] = await Promise.all([
            apiGetWorkspaces(),
            apiGetUsers(),
        ])
        setWorkspaces(workspacesRes.data ?? [])
        setUsers(usersRes.data ?? [])
    }, [])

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
        deliveryChannels: {
            email: policy.isFeatureAvailable('notificationEmailChannel'),
            sms: policy.isFeatureAvailable('notificationSmsChannel'),
            whatsApp: policy.isFeatureAvailable('notificationWhatsAppChannel'),
        },
        handleSubmit,
    }
}
