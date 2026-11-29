import { useEffect, useRef } from 'react'
import { useThemeStore } from '@/store/themeStore'
import { useSessionUser } from '@/store/authStore'
import { isFeatureAvailable } from '@/configs/features.config'
import {
    apiGetThemeSettings,
    apiSaveThemeSettings,
} from '@/infrastructure/api/settingsApi'
import type { GlobalThemeSettings } from '@/infrastructure/api/settingsApi'

export function useGlobalThemeSync() {
    const user = useSessionUser((s) => s.user)
    const isAdmin = user.authority?.includes('admin') ?? false
    const initialApplied = useRef(false)
    // /settings/theme doesn't exist on the backend — while the flag says
    // coming soon, don't fire it (no 404s in the network log).
    const syncEnabled = isFeatureAvailable('themeSync')

    useEffect(() => {
        if (!syncEnabled) return
        apiGetThemeSettings()
            .then(({ data }) => {
                if (!data) {
                    initialApplied.current = true
                    return
                }
                initialApplied.current = false
                const s = useThemeStore.getState()
                s.setMode(data.mode)
                s.setSchema(data.themeSchema)
                s.setDirection(data.direction)
                s.setLayout(data.layoutType)
                initialApplied.current = true
            })
            .catch(() => {
                initialApplied.current = true
            })
    }, [syncEnabled])

    useEffect(() => {
        if (!syncEnabled || !isAdmin) return
        const unsubscribe = useThemeStore.subscribe((state) => {
            if (!initialApplied.current) return
            const settings: GlobalThemeSettings = {
                mode: state.mode,
                themeSchema: state.themeSchema,
                direction: state.direction,
                layoutType: state.layout.type,
            }
            apiSaveThemeSettings(settings).catch(() => undefined)
        })
        return unsubscribe
    }, [isAdmin, syncEnabled])
}
