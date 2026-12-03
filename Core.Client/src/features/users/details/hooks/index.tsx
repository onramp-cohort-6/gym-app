import { useState, useEffect } from 'react'
import { useParams, useNavigate } from 'react-router'
import {
    apiGetUserById,
    apiDeleteUser,
    apiToggleUserActive,
} from '@/infrastructure/api/userApi'
import { apiGetRoles } from '@/infrastructure/api/roleApi'
import { apiGetActivity } from '@/infrastructure/api/activityApi'
import { useAuth } from '@/auth'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import type { IUser } from '@/domain/interfaces/IUser'
import type { IRole } from '@/domain/interfaces/IRole'
import type { IActivityLog } from '@/domain/interfaces/IActivityLog'
import type { UserDetailsState } from '../interfaces'

export default function useUserDetails(): UserDetailsState {
    const { id } = useParams<{ id: string }>()
    const navigate = useNavigate()
    // Identity writes (edit, delete, toggle active) are platform-admin only.
    const { user: sessionUser } = useAuth()
    const isSuperAdmin = sessionUser.authority?.includes('super_admin') ?? false

    const [user, setUser] = useState<IUser | null>(null)
    const [role, setRole] = useState<IRole | null>(null)
    const [activityLog, setActivityLog] = useState<IActivityLog[]>([])
    const [loading, setLoading] = useState(true)
    const [activityLoading, setActivityLoading] = useState(true)
    const [deleteDialogOpen, setDeleteDialogOpen] = useState(false)

    useEffect(() => {
        if (!id) return
        setLoading(true)
        apiGetUserById(id)
            .then((res) => {
                if (res.data) setUser(res.data)
            })
            .finally(() => setLoading(false))
    }, [id])

    useEffect(() => {
        apiGetRoles().then((res) => {
            if (user && res.data) {
                setRole(res.data.find((r) => r.id === user.roleId) ?? null)
            }
        })
    }, [user])

    useEffect(() => {
        if (!id) return
        setActivityLoading(true)
        apiGetActivity({ userId: id })
            .then((res) => setActivityLog(res.data?.items ?? []))
            .finally(() => setActivityLoading(false))
    }, [id])

    const onDelete = async () => {
        if (!id) return
        await apiDeleteUser(id)
        setDeleteDialogOpen(false)
        toast.push(<Notification title="User deleted" type="success" />, {
            placement: 'top-center',
        })
        navigate('/users')
    }

    const onToggleActive = async () => {
        if (!user) return
        await apiToggleUserActive(user.id, !user.isActive)
        toast.push(
            <Notification
                title={user.isActive ? 'User deactivated' : 'User activated'}
                type="success"
            />,
            { placement: 'top-center' },
        )
        setUser((prev) => (prev ? { ...prev, isActive: !prev.isActive } : prev))
    }

    return {
        user,
        role,
        isSuperAdmin,
        activityLog,
        loading,
        activityLoading,
        deleteDialogOpen,
        setDeleteDialogOpen,
        onDelete,
        onToggleActive,
    }
}
