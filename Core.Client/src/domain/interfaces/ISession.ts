/** Matches `SessionResponse` from `GET /account/sessions` (`AccountSessionsController.cs`). */
export interface ISession {
    sessionId: string
    ipAddress: string | null
    userAgent: string | null
    createdAt: string
    expiresAt: string
    isCurrentSession: boolean
    /** Rotation anomaly signal (advisory only; the session is never signed out by it). */
    isSuspicious: boolean
    /** Any of 'UserAgentChanged', 'RotationBurst', 'NetworkHopping'. */
    anomalyReasons: string[]
}
