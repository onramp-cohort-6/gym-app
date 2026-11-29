import type {
    AssistantSummary,
    FlaggedMember,
    MfaChannelImpact,
    MfaChannelState,
} from '@/infrastructure/api/platformApi'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

/** The switch dialog's current target. */
export interface PendingMfaChannelChange {
    state: MfaChannelState
    value: MfaChannelValue
    turnOn: boolean
    impact: MfaChannelImpact | null
}

export interface SupportOrganisationOption {
    id: string
    name: string
}

export interface SupportRoleOption {
    id: string
    name: string
}

export interface SignInGateState {
    /** True once the public settings were read (the switch is disabled until then). */
    gateSettingsLoaded: boolean
    /** The older flag that decides whether the gate can apply at all. */
    verificationRequired: boolean
    gateOn: boolean
    isGateSaving: boolean
    setSignInGate: (on: boolean) => Promise<void>
}

export interface PlatformState
    extends AssistantsState, AllowedDomainsState, SignInGateState {
    mfaChannels: MfaChannelState[]
    isMfaChannelsLoading: boolean
    pendingMfaChange: PendingMfaChannelChange | null
    /** The backend's refusal text when switching off would strand users (offers retire-before-off). */
    mfaNeedsRetire: string | null
    isMfaSubmitting: boolean
    retireDays: number
    openMfaChange: (state: MfaChannelState, turnOn: boolean) => Promise<void>
    closeMfaChange: () => void
    submitMfaChange: (password: string, retireFirst: boolean) => Promise<void>
    supportOrganisations: SupportOrganisationOption[]
    supportRoles: SupportRoleOption[]
    supportOrganisationId: string | null
    supportRoleId: string | null
    isSupportStarting: boolean
    selectSupportOrganisation: (id: string | null) => Promise<void>
    selectSupportRole: (id: string | null) => void
    startSupport: (password: string) => Promise<void>
}

export interface MfaChannelsSectionProps {
    channels: MfaChannelState[]
    isLoading: boolean
    pending: PendingMfaChannelChange | null
    needsRetire: string | null
    isSubmitting: boolean
    retireDays: number
    onOpen: (state: MfaChannelState, turnOn: boolean) => void
    onClose: () => void
    onSubmit: (password: string, retireFirst: boolean) => void
}

export interface SupportSessionSectionProps {
    organisations: SupportOrganisationOption[]
    roles: SupportRoleOption[]
    organisationId: string | null
    roleId: string | null
    isStarting: boolean
    onSelectOrganisation: (id: string | null) => void
    onSelectRole: (id: string | null) => void
    onStart: (password: string) => void
}

export interface NewAssistantForm {
    email: string
    username: string
    password: string
    firstName: string
    lastName: string
}

export interface AssistantsState {
    assistants: AssistantSummary[]
    isAssistantsLoading: boolean
    isAssistantsSaving: boolean
    grantRoles: SupportRoleOption[]
    createAssistant: (form: NewAssistantForm) => Promise<boolean>
    loadGrantRoles: (workspaceId: string | null) => Promise<void>
    saveAssistantGrants: (
        userId: string,
        grants: { workspaceId: string; roleId: string }[],
    ) => Promise<void>
}

export interface AllowedDomainsState {
    flaggedMembers: FlaggedMember[]
    isDomainsSaving: boolean
    loadFlaggedMembers: (workspaceId: string | null) => Promise<void>
    saveAllowedDomains: (
        workspaceId: string,
        domains: string[],
    ) => Promise<void>
}

export interface AssistantsSectionProps extends AssistantsState {
    organisations: SupportOrganisationOption[]
}

export interface AllowedDomainsSectionProps extends AllowedDomainsState {
    organisations: SupportOrganisationOption[]
}
