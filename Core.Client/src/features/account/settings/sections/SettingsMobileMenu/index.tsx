import Select from '@/kit/ui/Select'
import { viewFeatureFlags } from '../../constants'
import type { SettingsMenuProps, SettingsView } from '../../interfaces'

const baseOptions: { value: SettingsView; label: string }[] = [
    { value: 'profile', label: 'Profile' },
    { value: 'security', label: 'Security' },
    { value: 'mfa', label: 'Two-Factor Auth' },
    { value: 'sessions', label: 'Sessions' },
    { value: 'connected', label: 'Connected accounts' },
    { value: 'pushDevices', label: 'Push devices' },
    { value: 'notification', label: 'Notification' },
    { value: 'billing', label: 'Billing' },
    { value: 'integration', label: 'Integration' },
    { value: 'workspaces', label: 'Workspaces' },
    { value: 'language', label: 'Language' },
]

// A Select option can't carry the badge component — mark the label instead.
const options = baseOptions.map((o) =>
    viewFeatureFlags[o.value] ? { ...o, label: `${o.label} (coming soon)` } : o,
)

const SettingsMobileMenu = ({
    currentView,
    onChangeView,
}: SettingsMenuProps) => {
    return (
        <Select
            options={options}
            value={options.find((o) => o.value === currentView)}
            onChange={(opt) => {
                if (opt && 'value' in opt) {
                    onChangeView(
                        (opt as { value: SettingsView; label: string }).value,
                    )
                }
            }}
        />
    )
}

export default SettingsMobileMenu
