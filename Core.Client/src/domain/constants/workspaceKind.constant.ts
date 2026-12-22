/** Matches the backend enum `WorkspaceKind` (`Core.Domain/Identity/WorkspaceKind.cs`). */
export const WORKSPACE_KIND = {
    /** Created by signing up: the person's own workspace, where they are Admin. Not a gym. */
    personal: 0,
    /** Created by the platform admin for a client organisation. */
    managed: 1,
} as const
