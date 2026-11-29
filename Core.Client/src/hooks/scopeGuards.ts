import { getScopeEpoch } from '@/auth/sessionLifecycle'

/**
 * Whether a realtime connection is still allowed to write into app state.
 * A connection is live only while BOTH:
 *  - it is still the effect's current connection (`current === connection`)
 *    — an older connection whose cleanup replaced the ref can never write
 *    again; and
 *  - the scope epoch it was opened under is still the live epoch — events
 *    arriving after a 'workspace-changed' boundary but before the async
 *    `stop()` resolves carry the OLD scope's data and must be dropped.
 *
 * Pure and React-free so the guard semantics are unit-testable; the hook
 * wiring (that every handler/invoke actually consults it) is source
 * review.
 */
export function isLiveScopedConnection(
    current: unknown,
    connection: unknown,
    connectEpoch: number,
): boolean {
    return current === connection && getScopeEpoch() === connectEpoch
}
