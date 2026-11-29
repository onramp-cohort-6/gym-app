import Drawer from '@/kit/ui/Drawer'
import FeatureSwitchList from './FeatureSwitchList'
import useFeatureSwitches from './useFeatureSwitches'
import type { FeatureSwitchDrawerProps } from './interfaces'

/** A drawer with one feature switch list (an organisation's or a member's switches). */
const FeatureSwitchDrawer = ({
    isOpen,
    title,
    description,
    unavailableNote,
    load,
    save,
    onClose,
}: FeatureSwitchDrawerProps) => {
    const state = useFeatureSwitches({ load, save, active: isOpen })

    return (
        <Drawer
            isOpen={isOpen}
            title={title}
            width={440}
            onClose={onClose}
            onRequestClose={onClose}
        >
            <p className="mb-4 text-sm text-gray-500 dark:text-gray-400">
                {description}
            </p>
            <FeatureSwitchList
                items={state.items}
                isLoading={state.isLoading}
                savingKey={state.savingKey}
                unavailableNote={unavailableNote}
                onToggle={(key, enabled) => void state.toggle(key, enabled)}
            />
        </Drawer>
    )
}

export default FeatureSwitchDrawer
