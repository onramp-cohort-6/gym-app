import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import { HiCheck } from 'react-icons/hi'
import { useLocaleStore } from '@/store/localeStore'

/**
 * Moved here from the header (was `LanguageSelector`, a globe icon next to the notification
 * bell) — a full settings page gives room to show what's actually available today (just
 * English) versus what's planned, instead of a dropdown that implied every flag was live.
 */
const availableLanguages = [{ label: 'English', value: 'en', flag: 'US' }]

const comingSoonLanguages = [
    { label: 'Arabic', flag: 'SA' },
    { label: 'French', flag: 'FR' },
    { label: 'Spanish', flag: 'ES' },
    { label: 'German', flag: 'DE' },
]

const LanguageSection = () => {
    const { currentLang, setLang } = useLocaleStore((state) => state)

    return (
        <div className="flex flex-col gap-6">
            <div>
                <h4 className="mb-1">Language</h4>
                <p className="text-sm text-gray-500">
                    Choose the language the app is displayed in.
                </p>
            </div>

            <div className="flex flex-col gap-2">
                {availableLanguages.map((lang) => (
                    <button
                        key={lang.value}
                        type="button"
                        className={`flex items-center justify-between gap-3 px-4 py-3 rounded-lg border transition-colors ${
                            currentLang === lang.value
                                ? 'border-primary bg-primary-subtle'
                                : 'border-gray-200 dark:border-gray-600 hover:bg-gray-50 dark:hover:bg-gray-700'
                        }`}
                        onClick={() => setLang(lang.value)}
                    >
                        <span className="flex items-center gap-3">
                            <Avatar
                                size={24}
                                shape="circle"
                                src={`/img/countries/${lang.flag}.png`}
                            />
                            <span className="font-medium">{lang.label}</span>
                        </span>
                        {currentLang === lang.value && (
                            <HiCheck className="text-primary text-lg" />
                        )}
                    </button>
                ))}

                {comingSoonLanguages.map((lang) => (
                    <div
                        key={lang.label}
                        className="flex items-center justify-between gap-3 px-4 py-3 rounded-lg border border-gray-200 dark:border-gray-600 opacity-60 cursor-not-allowed"
                    >
                        <span className="flex items-center gap-3">
                            <Avatar
                                size={24}
                                shape="circle"
                                src={`/img/countries/${lang.flag}.png`}
                            />
                            <span className="font-medium">{lang.label}</span>
                        </span>
                        <Tag className="text-xs">Coming soon</Tag>
                    </div>
                ))}
            </div>
        </div>
    )
}

export default LanguageSection
