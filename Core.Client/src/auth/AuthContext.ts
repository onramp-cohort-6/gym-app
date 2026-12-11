import { createContext } from 'react'
import type {
    SignInCredential,
    SignUpCredential,
    AuthResult,
    User,
} from '@/@types/auth'
import type { IAppSettings } from '@/domain/interfaces/IAppSettings'

type Auth = {
    authenticated: boolean
    /** True until the boot-time silent refresh + settings fetch resolve. */
    isInitializing: boolean
    /** Feature flags from GET /settings — both false right now. Branch UI on these, don't hardcode. */
    settings: IAppSettings | null
    user: User
    signIn: (values: SignInCredential) => AuthResult
    /** Google sign-in / sign-up with the ID token from Google Identity Services (answers like signIn). */
    signInWithGoogle: (idToken: string, nonce: string) => AuthResult
    signUp: (values: SignUpCredential) => AuthResult
    signOut: () => void
    /** Ends the session like signOut but stays on the current route (used by the no-access screen). */
    signOutInPlace: () => Promise<void>
    /** Finishes a sign-in that went through the MFA challenge branch — called
     *  by the MfaVerify page once POST /auth/mfa/verify returns an access token. */
    completeMfaSignIn: (accessToken: string, email?: string) => void
    /** Called by the force-change-credentials screen after both calls succeed —
     *  mints a claim-free access token and routes into the app. */
    completeCredentialsChange: () => Promise<void>
    /** S6: adopt a support-session access token (no reload) and enter the app as the acted role. */
    startSupportSession: (accessToken: string) => void
    /** S6: leave the support session and return to the person's own session. */
    endSupportSession: () => Promise<void>
}

const defaultFunctionPlaceHolder = async (): AuthResult => {
    await new Promise((resolve) => setTimeout(resolve, 0))
    return {
        status: '',
        message: '',
    }
}

const AuthContext = createContext<Auth>({
    authenticated: false,
    isInitializing: true,
    settings: null,
    user: {},
    signIn: async () => defaultFunctionPlaceHolder(),
    signInWithGoogle: async () => defaultFunctionPlaceHolder(),
    signUp: async () => defaultFunctionPlaceHolder(),
    signOut: () => {},
    signOutInPlace: async () => {},
    completeMfaSignIn: () => {},
    completeCredentialsChange: async () => {},
    startSupportSession: () => {},
    endSupportSession: async () => {},
})

export default AuthContext
