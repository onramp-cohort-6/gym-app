/** Matches `SessionResponse` from `GET /account/sessions` (`AccountSessionsController.cs`). */
export interface ISession {
    sessionId: string
    ipAddress: string | null
    userAgent: string | null
    createdAt: string
    expiresAt: string
    isCurrentSession: boolean
}
