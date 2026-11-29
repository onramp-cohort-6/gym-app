import { useTranslation } from 'react-i18next'
import {
    PiEnvelopeSimpleOpenDuotone,
    PiHeadsetDuotone,
    PiGlobeSimpleDuotone,
    PiShieldCheckDuotone,
    PiToggleRightDuotone,
    PiUsersThreeDuotone,
    PiWarningOctagonDuotone,
} from 'react-icons/pi'
import Container from '@/kit/shared/Container'
import Tag from '@/kit/ui/Tag'
import usePlatformState from './hooks'
import PlatformCard from './sections/PlatformCard'
import MfaChannelsSection from './sections/MfaChannels'
import SupportSessionSection from './sections/SupportSession'
import AssistantsSection from './sections/Assistants'
import AllowedDomainsSection from './sections/AllowedDomains'
import SignInGateSection from './sections/SignInGate'
import DangerZoneSection from './sections/DangerZone'
import FeaturesSection from './sections/Features'

const OK =
    'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300'

/** Platform administration (platform admin only: the route is gated and every API call re-checks). */
const Platform = () => {
    const { t } = useTranslation()
    const state = usePlatformState()

    const mfaOn = state.mfaChannels.filter((c) => c.enabled).length

    return (
        <Container>
            <div className="mb-6">
                <h3>{t('platform.title')}</h3>
                <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">
                    {t('platform.pageDescription', {
                        defaultValue:
                            'Installation-wide settings. Only a platform admin sees this page, and every change is checked again on the server.',
                    })}
                </p>
            </div>

            <div className="grid items-start gap-4 xl:grid-cols-2">
                <div className="flex flex-col gap-4">
                    <PlatformCard
                        icon={<PiShieldCheckDuotone />}
                        title={t('platform.mfa.title')}
                        description={t('platform.mfa.subtitle')}
                        badge={
                            state.mfaChannels.length > 0 && (
                                <Tag className={mfaOn > 0 ? OK : undefined}>
                                    {t('platform.mfa.badge', {
                                        on: mfaOn,
                                        total: state.mfaChannels.length,
                                        defaultValue: '{{on}} of {{total}} on',
                                    })}
                                </Tag>
                            )
                        }
                    >
                        <MfaChannelsSection
                            channels={state.mfaChannels}
                            isLoading={state.isMfaChannelsLoading}
                            pending={state.pendingMfaChange}
                            needsRetire={state.mfaNeedsRetire}
                            isSubmitting={state.isMfaSubmitting}
                            retireDays={state.retireDays}
                            onOpen={state.openMfaChange}
                            onClose={state.closeMfaChange}
                            onSubmit={state.submitMfaChange}
                        />
                    </PlatformCard>

                    <PlatformCard
                        icon={<PiEnvelopeSimpleOpenDuotone />}
                        title="Require email verification at sign-in"
                        description="Block users with an unverified email until they enter the code we email them."
                        badge={
                            state.gateSettingsLoaded && (
                                <Tag className={state.gateOn ? OK : undefined}>
                                    {state.gateOn ? 'On' : 'Off'}
                                </Tag>
                            )
                        }
                    >
                        <SignInGateSection {...state} />
                    </PlatformCard>
                </div>

                <div className="flex flex-col gap-4">
                    <PlatformCard
                        icon={<PiHeadsetDuotone />}
                        title={t('platform.support.title')}
                        description={t('platform.support.subtitle')}
                    >
                        <SupportSessionSection
                            organisations={state.supportOrganisations}
                            roles={state.supportRoles}
                            organisationId={state.supportOrganisationId}
                            roleId={state.supportRoleId}
                            isStarting={state.isSupportStarting}
                            onSelectOrganisation={
                                state.selectSupportOrganisation
                            }
                            onSelectRole={state.selectSupportRole}
                            onStart={state.startSupport}
                        />
                    </PlatformCard>

                    <PlatformCard
                        icon={<PiUsersThreeDuotone />}
                        title={t('platform.assistants.title')}
                        description={t('platform.assistants.subtitle')}
                        badge={
                            !state.isAssistantsLoading && (
                                <Tag>{state.assistants.length}</Tag>
                            )
                        }
                    >
                        <AssistantsSection
                            {...state}
                            organisations={state.supportOrganisations}
                        />
                    </PlatformCard>

                    <PlatformCard
                        icon={<PiGlobeSimpleDuotone />}
                        title={t('platform.domains.title')}
                        description={t('platform.domains.subtitle')}
                    >
                        <AllowedDomainsSection
                            {...state}
                            organisations={state.supportOrganisations}
                        />
                    </PlatformCard>
                </div>
            </div>

            <PlatformCard
                className="mt-4"
                icon={<PiToggleRightDuotone />}
                title="Features"
                description="Switch a feature off for the whole platform. Organisation admins can narrow it further per organisation or member, but never switch it back on."
            >
                <FeaturesSection />
            </PlatformCard>

            <PlatformCard
                className="mt-4"
                tone="danger"
                icon={<PiWarningOctagonDuotone />}
                title={t('platform.dangerZone.title', {
                    defaultValue: 'Danger zone',
                })}
                description={t('platform.dangerZone.subtitle', {
                    defaultValue:
                        'Irreversible or emergency actions. Each one asks for your password again.',
                })}
            >
                <DangerZoneSection />
            </PlatformCard>
        </Container>
    )
}

export default Platform
