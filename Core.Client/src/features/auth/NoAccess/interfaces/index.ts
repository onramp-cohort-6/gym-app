import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'

/**
 * Where the no-access screen is:
 * - `checking`: reading the person's other gyms;
 * - `switching`: opening one gym (the one chosen, or the only candidate);
 * - `choose`: a gym was refused or there are several, so the remaining ones are listed (an empty list shows the message);
 * - `none`: no other gym to offer, the session is ended.
 */
export type NoAccessPhase = 'checking' | 'switching' | 'choose' | 'none'

/** Why the last attempt to open a gym did not end in the dashboard. */
export interface NoAccessNotice {
    /** `denied`: the role there has no dashboard access. `failed`: the switch request itself failed. */
    kind: 'denied' | 'failed'
    gymName: string
}

export interface NoAccessState {
    phase: NoAccessPhase
    /** Gyms the person could still open: usable, not the current one, and a role other than the default Member. */
    candidates: WorkspaceMembership[]
    /** The gym being opened while `phase` is `switching`. */
    target: WorkspaceMembership | null
    notice: NoAccessNotice | null
    /** Switches to one of the candidates and, when its role has dashboard access, opens the dashboard there. */
    openWorkspace: (workspaceId: string) => void
    /** Ends the session if it is still live and sends the person to the sign-in page. */
    signInAgain: () => void
}

export interface NoAccessMessageProps {
    notice: NoAccessNotice | null
    /** Ends the session if it is still live and sends the person to the sign-in page. */
    onSignInAgain: () => void
}

export interface NoAccessProgressProps {
    /** The gym being opened, or null while the other gyms are being read. */
    gymName: string | null
}

export interface NoAccessWorkspacesProps {
    workspaces: WorkspaceMembership[]
    notice: NoAccessNotice | null
    onOpen: (workspaceId: string) => void
    onSignInAgain: () => void
}
