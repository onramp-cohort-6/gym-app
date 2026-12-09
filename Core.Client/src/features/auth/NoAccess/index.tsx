import Logo from '@/kit/template/Logo'
import { useThemeStore } from '@/store/themeStore'
import { useNoAccess } from './hooks'
import NoAccessMessage from './sections/NoAccessMessage'

/**
 * Shown to a signed-in person whose role does not include dashboard.access (members). The page only composes the
 * message; the hook ends the session. It is a public route that PublicRoute does not bounce while the session ends.
 */
const NoAccess = () => {
    const mode = useThemeStore((state) => state.mode)
    const { signInAgain } = useNoAccess()

    return (
        <>
            <div className="mb-8">
                <Logo
                    type="streamline"
                    mode={mode}
                    imgClass="mx-auto"
                    logoWidth={60}
                />
            </div>
            <NoAccessMessage onSignInAgain={signInAgain} />
        </>
    )
}

export default NoAccess
