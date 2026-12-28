import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useAuth } from '@/auth'
import useAppSettings from '@/hooks/useAppSettings'
import GoogleSignInButton from './index'
import type { GoogleContinueProps } from './interfaces'

/**
 * "or" divider plus Google's button for the sign-in and sign-up pages. Renders NOTHING (so no Google script is
 * loaded and no request is made) unless the public settings report `googleSignIn: true`.
 */
const GoogleContinue = ({ text, setMessage }: GoogleContinueProps) => {
    const { googleSignIn, googleClientId } = useAppSettings()
    const { signInWithGoogle } = useAuth()
    const [busy, setBusy] = useState(false)
    const { t } = useTranslation()

    if (!googleSignIn || !googleClientId) return null

    const onCredential = async (idToken: string, nonce: string) => {
        setBusy(true)
        const result = await signInWithGoogle(idToken, nonce)
        if (result?.status === 'failed') setMessage?.(result.message)
        setBusy(false)
    }

    return (
        <div className="mt-6" aria-busy={busy}>
            <div className="flex items-center gap-3 mb-4 text-gray-400">
                <div className="flex-1 border-t border-gray-200 dark:border-gray-600" />
                <span className="text-sm">{t('signIn.or')}</span>
                <div className="flex-1 border-t border-gray-200 dark:border-gray-600" />
            </div>
            <div className={busy ? 'opacity-60 pointer-events-none' : ''}>
                <GoogleSignInButton
                    clientId={googleClientId}
                    text={text}
                    className="flex justify-center"
                    onCredential={onCredential}
                    onLoadError={() =>
                        setMessage?.(t('signIn.googleLoadFailed'))
                    }
                />
            </div>
        </div>
    )
}

export default GoogleContinue
