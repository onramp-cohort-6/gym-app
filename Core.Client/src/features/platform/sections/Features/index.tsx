import FeatureSwitchList from '@/components/FeatureSwitches/FeatureSwitchList'
import useFeatureSwitches from '@/components/FeatureSwitches/useFeatureSwitches'
import {
    apiGetPlatformFeatures,
    apiSetPlatformFeature,
} from '@/infrastructure/api/featureSwitchApi'
import usePlatformRefresh from '../../hooks/usePlatformRefresh'

/** Every registry feature with its platform switch. Off here means off for everyone (organisations and members cannot turn it back on). */
const FeaturesSection = () => {
    const refreshShared = usePlatformRefresh()
    const state = useFeatureSwitches({
        load: apiGetPlatformFeatures,
        save: apiSetPlatformFeature,
        active: true,
        onChanged: () => void refreshShared(),
    })

    return (
        <FeatureSwitchList
            items={state.items}
            isLoading={state.isLoading}
            savingKey={state.savingKey}
            unavailableNote=""
            onToggle={(key, enabled) => void state.toggle(key, enabled)}
        />
    )
}

export default FeaturesSection
