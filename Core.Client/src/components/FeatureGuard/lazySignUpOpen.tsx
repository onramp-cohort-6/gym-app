import { lazy } from 'react'
import { Navigate } from 'react-router'
import useAppSettings from '@/hooks/useAppSettings'
import type { ComponentType, LazyExoticComponent } from 'react'

/**
 * Lazy route component for `/sign-up`: renders the page only while public sign-up is open (the
 * public `GET /settings` flag `signUpOpen`); otherwise goes back to sign-in. Renders nothing while
 * the settings load (fail closed). A UI hint only; the API refuses a closed sign-up itself.
 */
export function lazySignUpOpen<C extends ComponentType>(
    importer: () => Promise<{ default: C }>,
): LazyExoticComponent<C> {
    return lazy(async () => {
        const module = await importer()
        const Page = module.default as ComponentType<Record<string, unknown>>
        const Guarded = (props: Record<string, unknown>) => {
            const { isLoading, signUpOpen } = useAppSettings()
            if (isLoading) return null
            if (!signUpOpen) return <Navigate replace to="/sign-in" />
            return <Page {...props} />
        }
        return { default: Guarded as unknown as C }
    })
}
