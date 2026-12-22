import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { useAuth } from '@/auth'
import { extractUserFromJwt } from '@/auth/sessionScope'
import { switchWorkspaceSession } from '@/auth/switchWorkspaceSession'
import { GYM_ROLE_ID, WORKSPACE_KIND } from '@/domain/constants'
import { hasDashboardAccess } from '@/hooks/useDashboardAccess'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'
import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'
import type {
    NoAccessNotice,
    NoAccessPhase,
    NoAccessState,
} from '../interfaces'

const gymName = (w: WorkspaceMembership) => w.displayName || w.workspaceName

/**
 * The gyms worth offering to a session that has no dashboard access in its current gym: usable, not the current
 * one, not a Personal workspace (a self-registered member is Admin of their own), and a role other than the default
 * Member (compared by id, never by name). Most senior role first. A custom role can still lack dashboard access:
 * that is only known after switching, so it is checked then.
 */
function pickCandidates(workspaces: WorkspaceMembership[]) {
    return workspaces
        .filter(
            (w) =>
                w.isWorkspaceActive &&
                !w.isCurrent &&
                w.kind !== WORKSPACE_KIND.personal &&
                w.roleId !== GYM_ROLE_ID.member,
        )
        .sort(
            (a, b) =>
                a.roleLevel - b.roleLevel ||
                gymName(a).localeCompare(gymName(b)),
        )
}

/**
 * The no-access screen. A session that reaches it has no dashboard.access in its current gym. It reads the person's
 * gyms once (GET /auth/my-workspaces): with no candidate the session is ended; with one the switch happens by itself;
 * with several the person chooses. After a switch the new token's permissions are read: with dashboard access the
 * app reloads into that gym, without it the screen says so and offers the rest, or ends the session when none is left.
 * It never switches by itself twice.
 * The session stays live while there is something to choose, and ends when the person asks to sign in again.
 */
export function useNoAccess(): NoAccessState {
    const { authenticated, signOutInPlace } = useAuth()
    const navigate = useNavigate()
    const started = useRef(false)
    const [phase, setPhase] = useState<NoAccessPhase>(
        authenticated ? 'checking' : 'none',
    )
    const [candidates, setCandidates] = useState<WorkspaceMembership[]>([])
    const [target, setTarget] = useState<WorkspaceMembership | null>(null)
    const [notice, setNotice] = useState<NoAccessNotice | null>(null)

    const endSession = () => {
        setPhase('none')
        void signOutInPlace()
    }

    const open = async (
        workspace: WorkspaceMembership,
        offered: WorkspaceMembership[],
    ) => {
        setTarget(workspace)
        setNotice(null)
        setPhase('switching')
        try {
            const accessToken = await switchWorkspaceSession(
                workspace.workspaceId,
            )
            if (
                accessToken &&
                hasDashboardAccess(extractUserFromJwt(accessToken).authority)
            ) {
                // Same as the workspace switcher: reload so every store starts from the new gym's token.
                window.location.href = '/'
                return
            }
            setNotice({ kind: 'denied', gymName: gymName(workspace) })
            const remaining = offered.filter(
                (w) => w.workspaceId !== workspace.workspaceId,
            )
            setCandidates(remaining)
            if (remaining.length === 0) {
                endSession()
                return
            }
        } catch {
            setNotice({ kind: 'failed', gymName: gymName(workspace) })
        }
        setPhase('choose')
    }

    useEffect(() => {
        if (!authenticated || started.current) return
        started.current = true

        apiGetMyWorkspaces()
            .then((res) => {
                const list = pickCandidates(res.data ?? [])
                if (list.length === 0) {
                    endSession()
                    return
                }
                setCandidates(list)
                if (list.length === 1) {
                    void open(list[0], list)
                    return
                }
                setPhase('choose')
            })
            .catch(endSession)
        // Runs once per signed-in visit (`started`); `open` and `endSession` are new on every render.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [authenticated])

    const openWorkspace = (workspaceId: string) => {
        const workspace = candidates.find((w) => w.workspaceId === workspaceId)
        if (workspace && phase !== 'switching') void open(workspace, candidates)
    }

    const signInAgain = () => {
        const finish = async () => {
            if (authenticated) await signOutInPlace()
            navigate('/sign-in', { replace: true })
        }
        void finish()
    }

    return { phase, candidates, target, notice, openWorkspace, signInAgain }
}
