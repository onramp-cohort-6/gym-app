import { Navigate } from 'react-router'
import { useMePolicy } from '@/hooks/useMePolicy'
import type { FeatureGuardProps } from './interfaces'

/**
 * Renders its children only when the feature is usable for the signed-in user in the session
 * organisation. A hidden feature goes to access-denied. While the policy is still loading nothing
 * renders (fail closed, no flash). A UI hint only; the API gate is the truth.
 */
const FeatureGuard = ({ featureKey, children }: FeatureGuardProps) => {
    const { isReady, isFeatureEnabled } = useMePolicy()

    if (!isReady) return null
    if (!isFeatureEnabled(featureKey)) {
        return <Navigate replace to="/access-denied" />
    }
    return <>{children}</>
}

export default FeatureGuard
