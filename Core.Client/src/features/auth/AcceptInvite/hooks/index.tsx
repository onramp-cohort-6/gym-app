import { useEffect, useState } from 'react'
import { useParams } from 'react-router'
import { showApiErrorToast as showErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetWorkspaceInvite,
    apiAcceptWorkspaceInvite,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceInvitePreview } from '@/infrastructure/api/workspaceApi'
import { ApiError, UnprocessableEntityError } from '@/core'
import type { AcceptInviteState } from '../interfaces'

export default function useAcceptInvite(): AcceptInviteState {
    const { token } = useParams<{ token: string }>()

    const [preview, setPreview] = useState<WorkspaceInvitePreview | null>(null)
    const [loadError, setLoadError] = useState<string | null>(null)
    const [isLoading, setIsLoading] = useState(true)

    const [firstName, setFirstName] = useState('')
    const [lastName, setLastName] = useState('')
    const [password, setPassword] = useState('')
    // One 422 entry per broken password rule — kept as a list so the field
    // can show them all, not just the first.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [isAccepted, setIsAccepted] = useState(false)

    useEffect(() => {
        if (!token) return
        apiGetWorkspaceInvite(token)
            .then((res) => {
                if (res.data) setPreview(res.data)
                else setLoadError('This invite link is invalid or has expired.')
            })
            .catch((error) => {
                setLoadError(
                    error instanceof ApiError
                        ? error.message
                        : 'This invite link is invalid or has expired.',
                )
            })
            .finally(() => setIsLoading(false))
    }, [token])

    const handleSubmit = async () => {
        if (!token) return
        setIsSubmitting(true)
        setPasswordRuleErrors([])
        try {
            await apiAcceptWorkspaceInvite(token, {
                firstName,
                lastName,
                password,
            })
            setIsAccepted(true)
        } catch (error) {
            if (error instanceof UnprocessableEntityError && error.errors) {
                // Password rule entries render as a list under the field;
                // other field errors still go through the toast.
                const entries = Object.entries(error.errors)
                const passwordMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'password',
                )?.[1]
                const otherErrors = Object.fromEntries(
                    entries.filter(
                        ([field]) => field.toLowerCase() !== 'password',
                    ),
                )
                if (passwordMessages?.length) {
                    setPasswordRuleErrors(passwordMessages)
                }
                if (Object.keys(otherErrors).length > 0) {
                    showErrorToast(
                        new UnprocessableEntityError(
                            error.message,
                            otherErrors,
                            error.code,
                        ),
                        'Unable to accept this invite',
                    )
                } else if (!passwordMessages?.length) {
                    showErrorToast(error, 'Unable to accept this invite')
                }
            } else {
                showErrorToast(error, 'Unable to accept this invite')
            }
        } finally {
            setIsSubmitting(false)
        }
    }

    return {
        preview,
        loadError,
        isLoading,
        firstName,
        lastName,
        password,
        passwordRuleErrors,
        isSubmitting,
        isAccepted,
        setFirstName,
        setLastName,
        setPassword,
        handleSubmit,
    }
}
