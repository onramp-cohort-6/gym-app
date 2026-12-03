import { useState } from 'react'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Switcher from '@/kit/ui/Switcher'
import Tag from '@/kit/ui/Tag'
import Button from '@/kit/ui/Button'
import { PiGearDuotone } from 'react-icons/pi'
import IntegrationDetail from './IntegrationDetail'
import type { IntegrationSectionProps } from '../../interfaces'
import type { Integration } from '@/domain/interfaces/IAccountSettings'

const IntegrationSection = ({
    integrations,
    onToggle,
    onUpdateSettings,
    canSendTestEmail,
}: IntegrationSectionProps) => {
    const [configuringId, setConfiguringId] = useState<string | null>(null)

    // Configuring an integration swaps this whole tab's content for a full section (same in-place
    // pattern every other Settings tab uses) instead of squeezing the form, the templates and, for
    // Resend, the test-send panel into a fixed-width modal.
    const configuring = integrations.find((i) => i.id === configuringId) ?? null
    if (configuring) {
        return (
            <IntegrationDetail
                integration={configuring}
                canSendTestEmail={canSendTestEmail}
                onBack={() => setConfiguringId(null)}
                onToggle={onToggle}
                // The detail stays open after saving so the test-email panel (and the templates)
                // are right there; "Back to Integrations" is the only way out.
                onSave={onUpdateSettings}
            />
        )
    }

    return (
        <div className="flex flex-col gap-4">
            <p className="text-sm text-gray-400">
                App-wide integrations, managed by a Super Admin — toggling one
                here affects the whole app, not just your account.
            </p>
            <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
                {integrations.map((integration: Integration) => (
                    <AdaptiveCard key={integration.id}>
                        <div className="flex items-start justify-between gap-3">
                            <div className="flex items-center gap-3">
                                {integration.img && (
                                    <img
                                        src={integration.img}
                                        alt={integration.name}
                                        className="w-10 h-10 object-contain"
                                        onError={(e) => {
                                            ;(
                                                e.target as HTMLImageElement
                                            ).style.display = 'none'
                                        }}
                                    />
                                )}
                                <div>
                                    <p className="font-semibold">
                                        {integration.name}
                                    </p>
                                    <p className="text-sm text-gray-500">
                                        {integration.description}
                                    </p>
                                </div>
                            </div>
                            <Switcher
                                checked={integration.isEnabled}
                                onChange={(checked) =>
                                    onToggle(integration.id, checked)
                                }
                            />
                        </div>
                        <div className="mt-3 flex items-center justify-between">
                            <Tag>{integration.category}</Tag>
                            {integration.settingsSchemaJson && (
                                <Button
                                    size="xs"
                                    variant="plain"
                                    icon={<PiGearDuotone />}
                                    onClick={() =>
                                        setConfiguringId(integration.id)
                                    }
                                >
                                    Configure
                                </Button>
                            )}
                        </div>
                    </AdaptiveCard>
                ))}
                {integrations.length === 0 && (
                    <p className="text-center text-gray-400 py-8 col-span-full">
                        No integrations configured
                    </p>
                )}
            </div>
        </div>
    )
}

export default IntegrationSection
