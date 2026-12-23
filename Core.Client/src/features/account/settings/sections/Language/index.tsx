import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import { HiCheck } from 'react-icons/hi'
import { useTranslation } from 'react-i18next'
import { languages } from '@/configs/languages.config'
import { useLocaleStore } from '@/store/localeStore'

/**
 * Moved here from the header (was `LanguageSelector`, a globe icon next to the notification
 * bell) — a full settings page gives room to show what's actually available versus what's
 * planned, instead of a dropdown that implied every flag was live.
 */
const comingSoonLanguages = [
    { key: 'french', flag: 'FR' },
    { key: 'spanish', flag: 'ES' },
    { key: 'german', flag: 'DE' },
]

const LanguageSection = () => {
    const { currentLang, setLang } = useLocaleStore((state) => state)

    const { t } = useTranslation()

    return (
        <div className="flex flex-col gap-6">
            <div>
                <h4 className="mb-1">{t('language.title')}</h4>
                <p className="text-sm text-gray-500">
                    {t('language.description')}
                </p>
            </div>

            <div className="flex flex-col gap-2">
                {languages.map((lang) => (
                    <button
                        key={lang.code}
                        type="button"
                        className={`flex items-center justify-between gap-3 px-4 py-3 rounded-lg border transition-colors ${
                            currentLang === lang.code
                                ? 'border-primary bg-primary-subtle'
                                : 'border-gray-200 dark:border-gray-600 hover:bg-gray-50 dark:hover:bg-gray-700'
                        }`}
                        onClick={() => setLang(lang.code)}
                    >
                        <span className="flex items-center gap-3">
                            <Avatar
                                size={24}
                                shape="circle"
                                src={`/img/countries/${lang.flag}.png`}
                            />
                            <span className="font-medium">{lang.label}</span>
                        </span>
                        {currentLang === lang.code && (
                            <HiCheck className="text-primary text-lg" />
                        )}
                    </button>
                ))}

                {comingSoonLanguages.map((lang) => (
                    <div
                        key={lang.key}
                        className="flex items-center justify-between gap-3 px-4 py-3 rounded-lg border border-gray-200 dark:border-gray-600 opacity-60 cursor-not-allowed"
                    >
                        <span className="flex items-center gap-3">
                            <Avatar
                                size={24}
                                shape="circle"
                                src={`/img/countries/${lang.flag}.png`}
                            />
                            <span className="font-medium">
                                {t(`language.${lang.key}`)}
                            </span>
                        </span>
                        <Tag className="text-xs">
                            {t('language.comingSoon')}
                        </Tag>
                    </div>
                ))}
            </div>
        </div>
    )
}

export default LanguageSection
