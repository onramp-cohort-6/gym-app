import { useState, useEffect, useCallback } from 'react'
import { apiGetUsers } from '@/infrastructure/api/userApi'
import { useRolePermissionsStore } from '../store/rolePermissionsStore'
import type {
    User,
    Users,
    GetRolesPermissionsUsersResponse,
    MutateRolesPermissionsUsersResponse,
} from '../types'
import type { IUser } from '@/domain/interfaces/IUser'

function mapToUser(u: IUser): User {
    return {
        id: u.id,
        name: u.displayName ?? u.email,
        email: u.email,
        img: u.avatarUrl ?? '',
        role: u.roleId,
        lastOnline: 0,
        status: u.isActive ? 'active' : 'blocked',
    }
}

export default function useRolePermissionsUsers() {
    const { tableData, filterData } = useRolePermissionsStore()

    const [allUsers, setAllUsers] = useState<Users>([])
    const [isLoading, setIsLoading] = useState(false)
    const [error, setError] = useState<Error | null>(null)
    const [overrideData, setOverrideData] =
        useState<GetRolesPermissionsUsersResponse | null>(null)

    const fetchUsers = useCallback(async () => {
        setIsLoading(true)
        try {
            const result = await apiGetUsers()
            const mapped = (result.data ?? []).map(mapToUser)
            setAllUsers(mapped)
            setOverrideData(null)
        } catch (err) {
            setError(
                err instanceof Error ? err : new Error('Failed to fetch users'),
            )
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        fetchUsers()
    }, [fetchUsers])

    const mutate: MutateRolesPermissionsUsersResponse = (
        data: GetRolesPermissionsUsersResponse,
    ) => {
        setOverrideData(data)
    }

    const sourceList = overrideData ? overrideData.list : allUsers

    const filteredList = sourceList.filter((user) => {
        const matchesQuery =
            !tableData.query ||
            user.name.toLowerCase().includes(tableData.query.toLowerCase()) ||
            user.email.toLowerCase().includes(tableData.query.toLowerCase())
        const matchesStatus =
            !filterData.status || user.status === filterData.status
        const matchesRole = !filterData.role || user.role === filterData.role
        return matchesQuery && matchesStatus && matchesRole
    })

    const total = overrideData ? overrideData.total : filteredList.length
    const pageIndex = tableData.pageIndex as number
    const pageSize = tableData.pageSize as number
    const userList = filteredList.slice(
        (pageIndex - 1) * pageSize,
        pageIndex * pageSize,
    )

    return {
        userList,
        userListTotal: total,
        error,
        isLoading,
        mutate,
    }
}
