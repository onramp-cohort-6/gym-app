import { createElement, useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetAppSettings,
    apiUpdateAppSettings,
} from '@/infrastructure/api/appSettingsApi'
import { apiCompleteSetup } from '@/infrastructure/api/featureSwitchApi'
import { apiCreateWorkspace } from '@/infrastructure/api/workspaceApi'
import usePlatformRefresh from '@/features/platform/hooks/usePlatformRefresh'
import type { SetupState, SetupStep } from '../interfaces'

const STEPS = ['features', 'security', 'organisation', 'finish'] as const

const FINISH_MESSAGES = [
    'Saving your platform settings...',
    'Applying the feature switches...',
    'Preparing your workspace...',
    'Almost there...',
] as const
const MESSAGE_MS = 1200

const useSetupState = (): SetupState => {
    const navigate = useNavigate()
    const refreshShared = usePlatformRefresh()
    const [stepIndex, setStepIndex] = useState(0)
    const [requireEmailVerification, setRequireVerification] = useState(false)
    const [mfaFeatureEnabled, setMfaEnabled] = useState(true)
    const [isSettingsSaving, setSettingsSaving] = useState(false)
    const [organisationName, setOrganisationName] = useState('')
    const [createdOrganisation, setCreatedOrganisation] = useState<
        string | null
    >(null)
    const [isOrganisationSaving, setOrganisationSaving] = useState(false)
    const [isFinishing, setFinishing] = useState(false)
    const [messageIndex, setMessageIndex] = useState(0)

    useEffect(() => {
        apiGetAppSettings()
            .then((res) => {
                if (!res.data) return
                setRequireVerification(res.data.requireEmailVerification)
                setMfaEnabled(res.data.mfaFeatureEnabled)
            })
            .catch(() => undefined)
    }, [])

    useEffect(() => {
        if (!isFinishing) return
        const id = window.setInterval(
            () =>
                setMessageIndex((i) =>
                    Math.min(i + 1, FINISH_MESSAGES.length - 1),
                ),
            MESSAGE_MS,
        )
        return () => window.clearInterval(id)
    }, [isFinishing])

    const saveSettings = useCallback(
        async (verification: boolean, mfa: boolean) => {
            setSettingsSaving(true)
            try {
                await apiUpdateAppSettings({
                    requireEmailVerification: verification,
                    mfaFeatureEnabled: mfa,
                })
                setRequireVerification(verification)
                setMfaEnabled(mfa)
            } catch (error) {
                showApiErrorToast(error, 'Unable to save the setting')
            } finally {
                setSettingsSaving(false)
            }
        },
        [],
    )

    const createOrganisation = useCallback(async () => {
        const name = organisationName.trim()
        if (!name) return
        setOrganisationSaving(true)
        try {
            const res = await apiCreateWorkspace(name)
            setCreatedOrganisation(res.data?.workspaceName ?? name)
            setOrganisationName('')
        } catch (error) {
            showApiErrorToast(error, 'Unable to create the organisation')
        } finally {
            setOrganisationSaving(false)
        }
    }, [organisationName])

    const finish = useCallback(async () => {
        setMessageIndex(0)
        setFinishing(true)
        try {
            // Let the messages be read even when the server answers instantly.
            const minimum = new Promise((resolve) =>
                window.setTimeout(resolve, MESSAGE_MS * FINISH_MESSAGES.length),
            )
            await Promise.all([apiCompleteSetup(), minimum])
            await refreshShared()
            toast.push(
                createElement(Notification, {
                    title: 'Setup complete',
                    type: 'success',
                }),
            )
            navigate('/dashboard', { replace: true })
        } catch (error) {
            setFinishing(false)
            showApiErrorToast(error, 'Unable to finish the setup')
        }
    }, [navigate, refreshShared])

    const step: SetupStep = STEPS[stepIndex]

    return {
        step,
        stepIndex,
        steps: STEPS,
        isFirst: stepIndex === 0,
        isLast: stepIndex === STEPS.length - 1,
        next: () => setStepIndex((i) => Math.min(i + 1, STEPS.length - 1)),
        back: () => setStepIndex((i) => Math.max(i - 1, 0)),
        requireEmailVerification,
        mfaFeatureEnabled,
        isSettingsSaving,
        setRequireEmailVerification: (value) =>
            saveSettings(value, mfaFeatureEnabled),
        setMfaFeatureEnabled: (value) =>
            saveSettings(requireEmailVerification, value),
        organisationName,
        createdOrganisation,
        isOrganisationSaving,
        setOrganisationName,
        createOrganisation,
        isFinishing,
        finishMessage: FINISH_MESSAGES[messageIndex],
        finish,
    }
}

export default useSetupState
