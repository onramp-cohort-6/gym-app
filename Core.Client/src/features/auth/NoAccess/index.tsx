import Logo from '@/kit/template/Logo'
import { useThemeStore } from '@/store/themeStore'
import { useNoAccess } from './hooks'
import NoAccessMessage from './sections/NoAccessMessage'
import NoAccessProgress from './sections/NoAccessProgress'
import NoAccessWorkspaces from './sections/NoAccessWorkspaces'

/**
 * Shown to a signed-in person whose role in the current gym does not include dashboard.access (members). The page
 * only composes sections; the hook looks for another gym where the person is staff, opens it, or ends the session.
 * It is a public route that PublicRoute does not bounce while the session is still live.
 */
const NoAccess = () => {
    const mode = useThemeStore((state) => state.mode)
    const { phase, candidates, target, notice, openWorkspace, signInAgain } =
        useNoAccess()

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
            {phase === 'checking' && <NoAccessProgress gymName={null} />}
            {phase === 'switching' && (
                <NoAccessProgress
                    gymName={target?.displayName || target?.workspaceName || ''}
                />
            )}
            {phase === 'choose' && candidates.length > 0 && (
                <NoAccessWorkspaces
                    workspaces={candidates}
                    notice={notice}
                    onOpen={openWorkspace}
                    onSignInAgain={signInAgain}
                />
            )}
            {(phase === 'none' ||
                (phase === 'choose' && candidates.length === 0)) && (
                <NoAccessMessage notice={notice} onSignInAgain={signInAgain} />
            )}
        </>
    )
}

export default NoAccess
