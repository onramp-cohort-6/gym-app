// Browser page for scripts/feature-guard.test.mjs. Not part of the app: nothing in src imports it.
/* eslint-disable react-refresh/only-export-components -- a page entry, never hot reloaded */
import { Suspense, useEffect } from 'react'
import { createRoot } from 'react-dom/client'
import {
    BrowserRouter,
    Route,
    Routes,
    useLocation,
    useNavigate,
} from 'react-router'
import { lazyFeature } from '../lazyFeature'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import othersRoute from '@/configs/routes.config/othersRoute'
import AuthorityGuard from '@/routing/AuthorityGuard'

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))
const page = (text: string, delay: number) => async () => {
    await wait(delay)
    return { default: () => <p>{text}</p> }
}

const Shop = lazyFeature(FEATURE_KEYS.gymShop, page('shop page', 50))
// The real route entry, behind the same guard AllRoutes puts around it.
const accessDenied = othersRoute.find((route) => route.key === 'accessDenied')!
const AccessDenied = accessDenied.component
// What a signed-in manager holds: permission strings, no role names.
const userAuthority = ['shop.manage']

const Home = () => {
    const navigate = useNavigate()
    // Go to the guarded page from inside the app, as in the bug report.
    useEffect(() => void setTimeout(() => navigate('/shop'), 50), [navigate])
    return <p>home page</p>
}

const result = { redirects: 0, errors: [] as string[], beforePolicy: '' }

// Count every navigation to access-denied, pushed or replaced.
for (const method of ['pushState', 'replaceState'] as const) {
    const original = history[method].bind(history)
    history[method] = (data, unused, url) => {
        if (String(url).endsWith('/access-denied')) result.redirects++
        original(data, unused, url)
    }
}
console.error = (...args: unknown[]) => result.errors.push(String(args[0]))
window.onerror = (message) => void result.errors.push(String(message))

// The same boundary as src/features/Views.tsx: keyed on the location.
const Views = () => (
    <Suspense key={useLocation().key} fallback={<p>loading</p>}>
        <Routes>
            <Route element={<Home />} path="/" />
            <Route element={<Shop />} path="/shop" />
            <Route
                path={accessDenied.path}
                element={
                    <AuthorityGuard
                        authority={accessDenied.authority}
                        userAuthority={userAuthority}
                    >
                        <AccessDenied />
                    </AuthorityGuard>
                }
            />
        </Routes>
    </Suspense>
)

const root = document.getElementById('root')!
// No StrictMode: its doubled effects would hide whether one redirect happens.
createRoot(root).render(
    <>
        <BrowserRouter>
            <Views />
        </BrowserRouter>
    </>,
)

// The policy stub answers at 600 ms, so this reads the page while it is still loading.
setTimeout(() => (result.beforePolicy = root.textContent ?? ''), 400)
setTimeout(() => {
    document.title = 'done'
    document.body.dataset.result = encodeURIComponent(
        JSON.stringify({
            ...result,
            path: location.pathname,
            text: root.textContent,
        }),
    )
}, 2000)
