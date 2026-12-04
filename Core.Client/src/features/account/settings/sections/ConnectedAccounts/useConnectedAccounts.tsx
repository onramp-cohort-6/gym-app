import { useCallback, useEffect, useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetExternalLogins,
    apiLinkGoogleAccount,
    apiUnlinkExternalLogin,
} from '@/infrastructure/api/externalLoginApi'
import type { IExternalLoginsResponse } from '@/infrastructure/api/externalLoginApi'

const notify = (title: string, type: 'success' | 'danger') =>
    toast.push(<Notification title={title} type={type} />, {
        placement: 'top-center',
    })

const codeOf = (error: unknown): string | undefined =>
    typeof error === 'object' && error !== null && 'code' in error
        ? String((error as { code?: unknown }).code)
        : undefined

/**
 * State for the "Connected accounts" tab. `enabled` is false while Google sign-in is not available (no client
 * id configured, or switched off): then nothing is fetched at all.
 */
export default function useConnectedAccounts(enabled: boolean) {
    const [data, setData] = useState<IExternalLoginsResponse | null>(null)
    const [isLoading, setIsLoading] = useState(false)
    const [isBusy, setIsBusy] = useState(false)
    /** A Google token waiting for the account password (the Google email differs from the account's). */
    const [pendingToken, setPendingToken] = useState<{
        idToken: string
        nonce: string
    } | null>(null)

    const load = useCallback(async () => {
        setIsLoading(true)
        try {
            setData((await apiGetExternalLogins()).data ?? null)
        } catch (error) {
            showApiErrorToast(error, 'Unable to load connected accounts')
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        if (enabled) void load()
    }, [enabled, load])

    const link = async (idToken: string, nonce: string, password?: string) => {
        setIsBusy(true)
        try {
            await apiLinkGoogleAccount(idToken, nonce, password)
            setPendingToken(null)
            notify('Google account connected', 'success')
            await load()
        } catch (error) {
            if (codeOf(error) === 'ExternalLogin.PasswordRequired') {
                setPendingToken({ idToken, nonce })
            } else {
                showApiErrorToast(error, 'Unable to connect Google')
            }
        } finally {
            setIsBusy(false)
        }
    }

    const unlink = async (provider: string) => {
        setIsBusy(true)
        try {
            await apiUnlinkExternalLogin(provider)
            notify('Google account disconnected', 'success')
            await load()
        } catch (error) {
            showApiErrorToast(error, 'Unable to disconnect')
        } finally {
            setIsBusy(false)
        }
    }

    return {
        data,
        isLoading,
        isBusy,
        pendingToken,
        cancelPending: () => setPendingToken(null),
        link,
        unlink,
    }
}
