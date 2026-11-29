import FeatureSwitchList from '@/components/FeatureSwitches/FeatureSwitchList'
import useFeatureSwitches from '@/components/FeatureSwitches/useFeatureSwitches'
import {
    apiGetPlatformFeatures,
    apiSetPlatformFeature,
} from '@/infrastructure/api/featureSwitchApi'
import { FEATURE_INFO } from '../../setupInfo'

/** Step 1: which features the platform offers. Everything starts on. */
const FeaturesStep = () => {
    const state = useFeatureSwitches({
        load: apiGetPlatformFeatures,
        save: apiSetPlatformFeature,
        active: true,
    })

    return (
        <div>
            <p className="mb-4 text-sm text-gray-500 dark:text-gray-400">
                Choose which features your platform offers. You can change this
                later on the Platform page.
            </p>
            <FeatureSwitchList
                items={state.items}
                isLoading={state.isLoading}
                savingKey={state.savingKey}
                unavailableNote=""
                describe={(key) => FEATURE_INFO[key]}
                onToggle={(key, enabled) => void state.toggle(key, enabled)}
            />
        </div>
    )
}

export default FeaturesStep
