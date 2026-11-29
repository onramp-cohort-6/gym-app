import { useEffect } from 'react'
import { THEME_ENUM } from '@/domain/constants/theme.constant'
import { useThemeStore } from '@/store/themeStore'
import type { Mode } from '@/kit/types/theme'

// User toggles switch
//        │
//        ▼
// ModeSwitcher.tsx          ← UI trigger(a Switcher component)
// setIsDark('dark' | 'light')
//        │
//        ▼
// useDarkMode() hook        ← Returns[isEnabled, onModeChange]
// onModeChange(mode)
//        │
//        ▼
// themeStore.setMode()      ← Zustand store with persist(saved to localStorage key 'theme')
//        │
//        ├──► useDarkMode() re - renders  ← reads mode from store, computes isEnabled
//        │         │
//        │         ▼
//        │    useEffect: adds / removes 'dark' / 'light' CSS class on<html>
//        │
//        └──► Theme.tsx re - renders
//                  │
//                  ▼
// ConfigProvider  ← feeds { mode: 'dark' | 'light' } to all kit components

function useDarkMode(): [
    isEnabled: boolean,
    onModeChange: (mode: Mode) => void,
] {
    const mode = useThemeStore((state) => state.mode)
    const setMode = useThemeStore((state) => state.setMode)

    const { MODE_DARK, MODE_LIGHT } = THEME_ENUM

    const isEnabled = mode === MODE_DARK

    const onModeChange = (mode: Mode) => {
        setMode(mode)
    }

    useEffect(() => {
        if (window === undefined) {
            return
        }
        const root = window.document.documentElement
        root.classList.remove(isEnabled ? MODE_LIGHT : MODE_DARK)
        root.classList.add(isEnabled ? MODE_DARK : MODE_LIGHT)
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [isEnabled])

    return [isEnabled, onModeChange]
}

export default useDarkMode
