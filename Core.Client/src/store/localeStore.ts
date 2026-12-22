import appConfig from '@/configs/app.config'
import { create } from 'zustand'
import { devtools, persist } from 'zustand/middleware'
import i18n from '@/locales'
import dayjs from 'dayjs'
import { languages } from '@/configs/languages.config'
import { useThemeStore } from '@/store/themeStore'
import type { Language } from '@/configs/languages.config'

type LocaleState = {
    currentLang: string
    setLang: (payload: string) => void
}

const findLanguage = (code: string) =>
    languages.find((language) => language.code === code) ?? languages[0]

const applyLanguage = ({ code }: Language) => {
    i18n.changeLanguage(code)
    dayjs.locale(code)
    document.documentElement.lang = code
}

export const useLocaleStore = create<LocaleState>()(
    devtools(
        persist(
            (set) => ({
                currentLang: appConfig.locale,
                setLang: (lang: string) => {
                    const language = findLanguage(lang)
                    applyLanguage(language)
                    useThemeStore.getState().setDirection(language.direction)

                    return set({ currentLang: language.code })
                },
            }),
            {
                name: 'locale',
                onRehydrateStorage: () => (state) => {
                    const language = findLanguage(
                        state?.currentLang ?? appConfig.locale,
                    )
                    applyLanguage(language)
                    // A left-to-right language leaves the direction alone, so that a choice made
                    // in the preferences panel survives a reload.
                    if (language.direction === 'rtl') {
                        useThemeStore.getState().setDirection('rtl')
                    }
                },
            },
        ),
    ),
)
