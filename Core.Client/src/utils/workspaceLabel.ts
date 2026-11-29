import type { IWorkspace } from '@/domain/interfaces/IWorkspace'

/**
 * Many workspaces share the same name (every Personal workspace is called "Personal"), so a picker
 * shows the owner too: "Personal — Jane Doe (jane@acme.com)". With several admins the first is shown
 * plus "+N". A workspace with no admin falls back to its name alone.
 */
export const workspaceLabel = (workspace: IWorkspace): string => {
    const [first, ...others] = workspace.admins
    if (!first) return workspace.name

    const fullName = [first.firstName, first.lastName]
        .filter((part): part is string => !!part && part.trim().length > 0)
        .join(' ')
    const who = fullName
        ? first.email
            ? `${fullName} (${first.email})`
            : fullName
        : (first.email ?? '')
    if (!who) return workspace.name

    return `${workspace.name} — ${who}${others.length > 0 ? ` +${others.length}` : ''}`
}
