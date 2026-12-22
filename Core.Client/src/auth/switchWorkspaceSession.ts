import { tokenProvider } from '@/core'
import { apiSwitchWorkspace } from '@/infrastructure/api/workspaceApi'

/**
 * Moves the signed-in session to another workspace: asks the server for a token scoped to it (the refresh cookie
 * is rotated by the same call), keeps that token in memory and returns it, or null when the server sent none.
 * It does not reload the page. The caller decides what happens next: the workspace switcher and the no-access
 * screen reload into the app, but the no-access screen first reads the token's permissions.
 * Throws when the request fails (no active membership, workspace deactivated, network).
 */
export async function switchWorkspaceSession(
    workspaceId: string,
): Promise<string | null> {
    const res = await apiSwitchWorkspace(workspaceId)
    const accessToken = res.data?.accessToken
    if (!accessToken) return null
    tokenProvider.setToken(accessToken)
    return accessToken
}
