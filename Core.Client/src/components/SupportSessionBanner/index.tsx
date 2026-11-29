import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import { useAuth } from '@/auth'

/**
 * Always-visible strip while the session is a support session (S6): a platform admin or support
 * user acting as a chosen role. It says so, counts down to the token's end and offers "End session".
 * The token is short and cannot be refreshed — when it runs out the next call falls back to the
 * person's own session through the normal refresh path.
 */
const SupportSessionBanner = () => {
    const { t } = useTranslation()
    const { user, endSupportSession } = useAuth()
    const [now, setNow] = useState(() => Date.now())
    const [ending, setEnding] = useState(false)

    useEffect(() => {
        if (!user.supportSession) return
        const id = window.setInterval(() => setNow(Date.now()), 15_000)
        return () => window.clearInterval(id)
    }, [user.supportSession])

    if (!user.supportSession) return null

    const minutesLeft =
        user.supportSessionEndsAt != null
            ? Math.max(
                  0,
                  Math.ceil((user.supportSessionEndsAt * 1000 - now) / 60_000),
              )
            : null

    return (
        <div
            role="status"
            className="sticky top-0 z-50 flex flex-wrap items-center justify-center gap-3 bg-amber-500 px-4 py-2 text-sm font-semibold text-black"
        >
            <span>
                {t('supportSession.banner')}
                {minutesLeft !== null &&
                    ` — ${t('supportSession.minutesLeft', { count: minutesLeft })}`}
            </span>
            <Button
                size="xs"
                loading={ending}
                onClick={async () => {
                    setEnding(true)
                    try {
                        await endSupportSession()
                    } finally {
                        setEnding(false)
                    }
                }}
            >
                {t('supportSession.end')}
            </Button>
        </div>
    )
}

export default SupportSessionBanner
