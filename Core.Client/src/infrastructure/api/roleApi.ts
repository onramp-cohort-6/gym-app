import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { normalizeList } from './utils/normalizeList'
import {
    MAX_PAGE_SIZE,
    fetchAllPages,
    pageQuery,
    toPagedResult,
} from './utils/paging'
import type { PageParams, PagedResult } from './utils/paging'
import type { IRole } from '@/domain/interfaces/IRole'

/** GET /roles wire rows — `workspaceId` is optional on the wire, normalized to null. */
interface RoleWire extends Omit<IRole, 'workspaceId'> {
    workspaceId?: string | null
}

function toRole(wire: RoleWire): IRole {
    const { workspaceId, ...rest } = wire
    return { ...rest, workspaceId: workspaceId ?? null }
}

export interface CreateRoleInput {
    name: string
    description?: string
    level: number
    workspaceId?: string | null
    permissionNames: string[]
}

export interface UpdateRoleInput {
    name: string
    description?: string
    level: number
    workspaceId?: string | null
}

export interface AssignPermissionsDto {
    permissionNames: string[]
}

/** One page of the roles the caller may see; `search` matches the role name. */
export async function apiGetRolesPage(params: PageParams = {}) {
    const raw = await apiClient.get<PagedResult<RoleWire>>(
        `${endpointConfig.roles}${pageQuery(params)}`,
    )
    const result = handleResponse<ApiResponse<PagedResult<RoleWire>>>(raw)
    return { ...result, data: toPagedResult(result.data, toRole) }
}

/** Every role the caller may see, read page by page (role pickers and the permissions screens need the whole set). */
export async function apiGetRoles() {
    const data = await fetchAllPages(async (page) => {
        const res = await apiGetRolesPage({ page, pageSize: MAX_PAGE_SIZE })
        return res.data
    })
    return { data }
}

export async function apiCreateRole(data: CreateRoleInput) {
    const raw = await apiClient.post<string>(endpointConfig.roles, data)
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiUpdateRole(roleId: string, data: UpdateRoleInput) {
    const raw = await apiClient.put<void>(endpointConfig.roleById(roleId), data)
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiGetRolePermissions(roleId: string) {
    const raw = await apiClient.get<string[]>(
        endpointConfig.rolePermissions(roleId),
    )
    const result = handleResponse<ApiResponse<string[]>>(raw)
    return { ...result, data: normalizeList(result.data) }
}

export async function apiAssignRolePermissions(
    roleId: string,
    data: AssignPermissionsDto,
) {
    const raw = await apiClient.put<void>(
        endpointConfig.rolePermissions(roleId),
        data,
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiDeleteRole(roleId: string) {
    const raw = await apiClient.del<void>(endpointConfig.roleById(roleId))
    return handleResponse<ApiResponse<void>>(raw)
}
