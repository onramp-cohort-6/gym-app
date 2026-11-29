export type SetupStep = 'features' | 'security' | 'organisation' | 'finish'

export interface SetupState {
    step: SetupStep
    stepIndex: number
    steps: readonly SetupStep[]
    isFirst: boolean
    isLast: boolean
    next: () => void
    back: () => void
    /** Security step. */
    requireEmailVerification: boolean
    mfaFeatureEnabled: boolean
    isSettingsSaving: boolean
    setRequireEmailVerification: (value: boolean) => Promise<void>
    setMfaFeatureEnabled: (value: boolean) => Promise<void>
    /** Organisation step. */
    organisationName: string
    createdOrganisation: string | null
    isOrganisationSaving: boolean
    setOrganisationName: (value: string) => void
    createOrganisation: () => Promise<void>
    /** Finish step: a loading screen with rotating messages while the setup is completed. */
    isFinishing: boolean
    finishMessage: string
    finish: () => Promise<void>
}

export interface SetupStepProps {
    state: SetupState
}
