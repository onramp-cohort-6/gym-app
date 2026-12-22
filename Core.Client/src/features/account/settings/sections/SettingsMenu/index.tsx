import { ComingSoonBadge } from '@/components/ComingSoon'
import { viewFeatureFlags } from '../../constants'
import type { SettingsMenuProps, SettingsView } from '../../interfaces'

const menuItems: { key: SettingsView; label: string }[] = [
    { key: 'profile', label: 'Profile' },
    { key: 'security', label: 'Security' },
    { key: 'mfa', label: 'Two-Factor Auth' },
    { key: 'sessions', label: 'Sessions' },
    { key: 'connected', label: 'Connected accounts' },
    { key: 'pushDevices', label: 'Push devices' },
    { key: 'notification', label: 'Notification' },
    { key: 'billing', label: 'Billing' },
    { key: 'integration', label: 'Integration' },
    { key: 'workspaces', label: 'Workspaces' },
    { key: 'language', label: 'Language' },
]

const SettingsMenu = ({ currentView, onChangeView }: SettingsMenuProps) => {
    return (
        <div className="flex flex-col gap-1">
            {menuItems.map((item) => (
                <button
                    key={item.key}
                    type="button"
                    // `bg-primary`'s color is theme-preset-dependent (e.g. the "dark" preset sets
                    // it to pure white in dark mode) — pairing it with a hardcoded `text-white`
                    // made the active item unreadable (white text on a white pill) under that
                    // preset. `bg-primary-subtle`/`text-primary` is the same active-item pairing
                    // the main app sidebar itself uses (see `_menu-item.css`), and stays readable
                    // for every preset/mode combination since the text always reads in the primary
                    // hue rather than assuming it contrasts against a solid fill.
                    className={`text-start px-4 py-2 rounded-lg font-medium transition-colors ${
                        currentView === item.key
                            ? 'bg-primary-subtle text-primary'
                            : 'hover:bg-gray-100 dark:hover:bg-gray-700'
                    }`}
                    onClick={() => onChangeView(item.key)}
                >
                    <span className="flex items-center justify-between gap-2">
                        {item.label}
                        {viewFeatureFlags[item.key] && (
                            <ComingSoonBadge
                                feature={viewFeatureFlags[item.key]!}
                            />
                        )}
                    </span>
                </button>
            ))}
        </div>
    )
}

export default SettingsMenu
