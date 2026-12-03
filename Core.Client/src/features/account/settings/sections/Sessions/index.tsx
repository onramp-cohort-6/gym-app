import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import Table from '@/kit/ui/Table'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Loading from '@/kit/shared/Loading'
import { formatApiDateTime } from '@/utils/parseApiDate'
import type { SessionsSectionProps } from '../../interfaces'

const { Tr, Th, Td, THead, TBody } = Table

const formatDate = (iso: string) => formatApiDateTime(iso)

const ANOMALY_TEXT: Record<string, string> = {
    UserAgentChanged: 'a different browser or app used this session',
    RotationBurst: 'an unusually high number of renewals',
    NetworkHopping: 'used from several different networks',
}

const describeAnomaly = (reasons: string[]) =>
    `Unusual activity: ${reasons.map((r) => ANOMALY_TEXT[r] ?? r).join('; ')}. Sign out this session if you do not recognise it.`

const SessionsSection = ({
    sessions,
    isLoading,
    revokingSessionId,
    isRevokingOthers,
    onRevoke,
    onRevokeOthers,
}: SessionsSectionProps) => {
    const hasOtherSessions = sessions.some((s) => !s.isCurrentSession)

    return (
        <AdaptiveCard>
            <div className="flex items-center justify-between mb-6">
                <h5>Active Sessions</h5>
                <Button
                    size="sm"
                    variant="default"
                    loading={isRevokingOthers}
                    disabled={!hasOtherSessions}
                    onClick={onRevokeOthers}
                >
                    Sign out other sessions
                </Button>
            </div>
            <Loading loading={isLoading}>
                <div className="max-h-[32rem] overflow-auto rounded-lg">
                    <Table className="min-w-[680px]">
                        <THead>
                            <Tr>
                                <Th>Device / IP</Th>
                                <Th>Signed in</Th>
                                <Th>Expires</Th>
                                <Th></Th>
                            </Tr>
                        </THead>
                        <TBody>
                            {sessions.map((session) => (
                                <Tr key={session.sessionId}>
                                    <Td>
                                        <div className="flex items-center gap-2">
                                            <span className="truncate max-w-[280px]">
                                                {session.userAgent ??
                                                    'Unknown device'}
                                            </span>
                                            {session.isCurrentSession && (
                                                <Tag className="text-xs bg-primary-subtle text-primary border-0">
                                                    This device
                                                </Tag>
                                            )}
                                            {session.isSuspicious && (
                                                <Tooltip
                                                    title={describeAnomaly(
                                                        session.anomalyReasons,
                                                    )}
                                                >
                                                    <Tag className="text-xs bg-red-100 text-red-600 border-0">
                                                        Unusual activity
                                                    </Tag>
                                                </Tooltip>
                                            )}
                                        </div>
                                        <div className="text-xs text-gray-400">
                                            {session.ipAddress ?? 'Unknown IP'}
                                        </div>
                                    </Td>
                                    <Td>{formatDate(session.createdAt)}</Td>
                                    <Td>{formatDate(session.expiresAt)}</Td>
                                    <Td>
                                        {!session.isCurrentSession && (
                                            <Button
                                                size="sm"
                                                variant="plain"
                                                loading={
                                                    revokingSessionId ===
                                                    session.sessionId
                                                }
                                                onClick={() =>
                                                    onRevoke(session.sessionId)
                                                }
                                            >
                                                Sign out
                                            </Button>
                                        )}
                                    </Td>
                                </Tr>
                            ))}
                            {sessions.length === 0 && (
                                <Tr>
                                    <Td colSpan={4}>
                                        <p className="text-center text-gray-400 py-4">
                                            No active sessions found.
                                        </p>
                                    </Td>
                                </Tr>
                            )}
                        </TBody>
                    </Table>
                </div>
            </Loading>
        </AdaptiveCard>
    )
}

export default SessionsSection
