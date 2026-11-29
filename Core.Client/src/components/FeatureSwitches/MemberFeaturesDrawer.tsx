import { useCallback } from 'react'
import FeatureSwitchDrawer from './FeatureSwitchDrawer'
import {
    apiGetMemberFeatures,
    apiSetMemberFeature,
} from '@/infrastructure/api/featureSwitchApi'
import type { MemberFeaturesDrawerProps } from './interfaces'

/** One member's feature switches in one organisation (organisation admin or platform admin). */
const MemberFeaturesDrawer = ({
    workspaceId,
    userId,
    memberLabel,
    onClose,
}: MemberFeaturesDrawerProps) => {
    const load = useCallback(
        () => apiGetMemberFeatures(workspaceId, userId ?? ''),
        [workspaceId, userId],
    )
    const save = useCallback(
        (key: string, enabled: boolean) =>
            apiSetMemberFeature(workspaceId, userId ?? '', key, enabled),
        [workspaceId, userId],
    )

    return (
        <FeatureSwitchDrawer
            isOpen={userId !== null}
            title={`Features for ${memberLabel}`}
            description="Turn a feature off for this person in this organisation only. A feature the platform or the organisation switched off cannot be turned on here."
            unavailableNote="Switched off by the platform or the organisation"
            load={load}
            save={save}
            onClose={onClose}
        />
    )
}

export default MemberFeaturesDrawer
