export default interface ApiResponse<T = unknown> {
    status: number
    payload: T | null
    message?: string
    errors?: Record<string, string[]> | null
    /**
     * Stable machine-readable error id (e.g. "Users.CannotDeleteSelf"),
     * null on success. Branch UI logic on this, never on `message` text.
     */
    code?: string | null
}
