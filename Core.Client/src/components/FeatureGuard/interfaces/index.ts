import type { PropsWithChildren } from 'react'
import type { FeatureKey } from '@/configs/featureKeys'

export type FeatureGuardProps = PropsWithChildren<{
    featureKey: FeatureKey
}>
