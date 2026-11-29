import Tag from '@/kit/ui/Tag'
import type { ReactNode } from 'react'

export interface IntegrationStatusCardProps {
    hasSecret: boolean
    /** A key is saved but this server cannot read it (saved under another app folder or key ring). */
    secretUnreadable: boolean
    isEnabled: boolean
    /** The platform policy says this service can really send right now. */
    serviceActive: boolean
    /** The configured "Default From" address, shown so the admin sees who mail comes from. */
    from: string
    isEmail: boolean
}

const OK =
    'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300'
const BAD = 'bg-red-100 text-red-600 dark:bg-red-500/20 dark:text-red-300'

const Row = ({ label, children }: { label: string; children: ReactNode }) => (
    <div className="flex items-center justify-between gap-3 py-2">
        <span className="text-sm text-gray-500">{label}</span>
        <span className="text-sm font-semibold">{children}</span>
    </div>
)

/**
 * At-a-glance state of the integration (right column on desktop): is a readable key saved, is the
 * integration on, and does the platform consider the service active. Presentational only.
 */
const IntegrationStatusCard = ({
    hasSecret,
    secretUnreadable,
    isEnabled,
    serviceActive,
    from,
    isEmail,
}: IntegrationStatusCardProps) => (
    <div className="rounded-xl border border-gray-200 p-4 dark:border-gray-700">
        <h6 className="mb-1">Status</h6>
        <div className="divide-y divide-gray-200 dark:divide-gray-700">
            <Row label="API key">
                {!hasSecret ? (
                    <Tag>Not set</Tag>
                ) : secretUnreadable ? (
                    <Tag className={BAD}>Cannot be read: enter it again</Tag>
                ) : (
                    <Tag className={OK}>Saved</Tag>
                )}
            </Row>
            <Row label="Integration">
                <Tag className={isEnabled ? OK : undefined}>
                    {isEnabled ? 'On' : 'Off'}
                </Tag>
            </Row>
            {isEmail && (
                <>
                    <Row label="Email service">
                        <Tag className={serviceActive ? OK : BAD}>
                            {serviceActive ? 'Active' : 'Not active'}
                        </Tag>
                    </Row>
                    <Row label="Sends from">
                        <span className="font-mono text-xs">
                            {from || 'Not set'}
                        </span>
                    </Row>
                </>
            )}
        </div>
    </div>
)

export default IntegrationStatusCard
