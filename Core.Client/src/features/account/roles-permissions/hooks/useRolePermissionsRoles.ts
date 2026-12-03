import { useState, useEffect, useCallback } from 'react'
import { apiGetRoles } from '@/infrastructure/api/roleApi'
import type {
    Role,
    Roles,
    GetRolesPermissionsRolesResponse,
    MutateRolesPermissionsRolesResponse,
} from '../types'

function mapToRole(r: {
    id: string
    name: string
    description: string | null
}): Role {
    return {
        id: r.id,
        name: r.name,
        description: r.description ?? '',
        users: [],
        accessRight: {},
    }
}

export default function useRolePermissionsRoles() {
    const [roleList, setRoleList] = useState<Roles>([])
    const [isLoading, setIsLoading] = useState(false)
    const [error, setError] = useState<Error | null>(null)

    const fetchRoles = useCallback(async () => {
        setIsLoading(true)
        try {
            const result = await apiGetRoles()
            const mapped = (result.data ?? []).map(mapToRole)
            setRoleList(mapped)
        } catch (err) {
            setError(
                err instanceof Error ? err : new Error('Failed to fetch roles'),
            )
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        fetchRoles()
    }, [fetchRoles])

    const mutate: MutateRolesPermissionsRolesResponse = (
        data: GetRolesPermissionsRolesResponse,
    ) => {
        setRoleList(data)
    }

    return {
        roleList,
        error,
        isLoading,
        mutate,
    }
}
