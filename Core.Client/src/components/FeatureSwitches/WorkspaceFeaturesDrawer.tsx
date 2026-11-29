import { useCallback } from 'react'
import FeatureSwitchDrawer from './FeatureSwitchDrawer'
import {
    apiGetWorkspaceFeatures,
    apiSetWorkspaceFeature,
} from '@/infrastructure/api/featureSwitchApi'
import type { WorkspaceFeaturesDrawerProps } from './interfaces'

/** One organisation's feature switches (platform admin). */
const WorkspaceFeaturesDrawer = ({
    workspaceId,
    workspaceName,
    onClose,
}: WorkspaceFeaturesDrawerProps) => {
    const load = useCallback(
        () => apiGetWorkspaceFeatures(workspaceId ?? ''),
        [workspaceId],
    )
    const save = useCallback(
        (key: string, enabled: boolean) =>
            apiSetWorkspaceFeature(workspaceId ?? '', key, enabled),
        [workspaceId],
    )

    return (
        <FeatureSwitchDrawer
            isOpen={workspaceId !== null}
            title={`Features of ${workspaceName}`}
            description="Turn a feature off for everyone in this organisation. Its admin can then switch features off per member, but never on."
            unavailableNote="Switched off for the whole platform"
            load={load}
            save={save}
            onClose={onClose}
        />
    )
}

export default WorkspaceFeaturesDrawer
