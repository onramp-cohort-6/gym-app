import type { SettingsView } from './interfaces'
import type { FeatureKey } from '@/configs/features.config'

// Settings tabs whose feature isn't usable yet stay clickable (their pane
// renders the ComingSoonNotice) but carry the badge so the roadmap is visible.
// Shared by SettingsMenu (badge) and SettingsMobileMenu (label suffix).
export const viewFeatureFlags: Partial<Record<SettingsView, FeatureKey>> = {
    billing: 'billingPage',
    pushDevices: 'pushDevices',
}
