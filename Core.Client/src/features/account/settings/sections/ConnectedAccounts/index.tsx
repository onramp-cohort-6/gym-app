import { useState } from 'react'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Loading from '@/kit/shared/Loading'
import { ComingSoonNotice } from '@/components/ComingSoon'
import GoogleSignInButton from '@/components/GoogleSignIn'
import { useMePolicy } from '@/hooks/useMePolicy'
import useAppSettings from '@/hooks/useAppSettings'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import useConnectedAccounts from './useConnectedAccounts'

/**
 * Settings tab "Connected accounts" (Phase 9): link or unlink a Google account. While Google sign-in is not
 * available (no client id configured, or the Social sign-in switch is off) it shows the coming-soon notice and
 * makes no request and loads no Google script.
 */
const ConnectedAccountsSection = () => {
    const { isEnabled, isFeatureEnabled } = useMePolicy()
    const { googleClientId } = useAppSettings()
    const available =
        isEnabled('googleSignIn') &&
        isFeatureEnabled(FEATURE_KEYS.socialLogin) &&
        !!googleClientId
    const state = useConnectedAccounts(available)
    const [password, setPassword] = useState('')

    if (!available) {
        return (
            <ComingSoonNotice
                feature="socialLogin"
                title="Connected accounts"
            />
        )
    }

    const google = state.data?.logins.find((l) => l.provider === 'google')

    return (
        <AdaptiveCard>
            <h5 className="mb-2">Connected accounts</h5>
            <p className="text-sm text-gray-500 mb-6">
                Sign in with Google instead of typing your password.
            </p>
            <Loading loading={state.isLoading}>
                {google ? (
                    <div className="flex items-center justify-between gap-4 p-3 border rounded-lg">
                        <div>
                            <div className="font-semibold">Google</div>
                            <div className="text-sm text-gray-500">
                                {google.email ?? 'Connected'}
                            </div>
                        </div>
                        <Button
                            size="sm"
                            loading={state.isBusy}
                            disabled={!state.data?.canUnlink}
                            onClick={() => state.unlink('google')}
                        >
                            Disconnect
                        </Button>
                    </div>
                ) : (
                    <div className="flex flex-col gap-4">
                        <GoogleSignInButton
                            clientId={googleClientId!}
                            text="continue_with"
                            onCredential={(token, nonce) =>
                                state.link(token, nonce)
                            }
                        />
                        {state.pendingToken && (
                            <div className="flex flex-col gap-2 max-w-sm">
                                <p className="text-sm">
                                    That Google account has a different email
                                    address. Confirm your password to connect
                                    it.
                                </p>
                                <Input
                                    type="password"
                                    value={password}
                                    placeholder="Current password"
                                    onChange={(e) =>
                                        setPassword(e.target.value)
                                    }
                                />
                                <div className="flex gap-2">
                                    <Button
                                        size="sm"
                                        variant="solid"
                                        loading={state.isBusy}
                                        disabled={!password}
                                        onClick={() => {
                                            void state.link(
                                                state.pendingToken!.idToken,
                                                state.pendingToken!.nonce,
                                                password,
                                            )
                                            setPassword('')
                                        }}
                                    >
                                        Connect
                                    </Button>
                                    <Button
                                        size="sm"
                                        onClick={state.cancelPending}
                                    >
                                        Cancel
                                    </Button>
                                </div>
                            </div>
                        )}
                    </div>
                )}
                {google && state.data && !state.data.canUnlink && (
                    <p className="text-sm text-gray-500 mt-3">
                        Google is your only way to sign in. Use &quot;Forgot
                        password&quot; on the sign-in page to set a password,
                        then you can disconnect it.
                    </p>
                )}
            </Loading>
        </AdaptiveCard>
    )
}

export default ConnectedAccountsSection
