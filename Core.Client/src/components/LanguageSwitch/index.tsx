import classNames from 'classnames'
import { languages } from '@/configs/languages.config'
import { useLocaleStore } from '@/store/localeStore'
import type { LanguageSwitchProps } from './interfaces'

/** Offers the other languages before sign-in, where account settings are out of reach. */
const LanguageSwitch = ({ className }: LanguageSwitchProps) => {
    const { currentLang, setLang } = useLocaleStore((state) => state)

    return (
        <div className={classNames('flex gap-3', className)}>
            {languages
                .filter((language) => language.code !== currentLang)
                .map((language) => (
                    <button
                        key={language.code}
                        type="button"
                        lang={language.code}
                        className="font-semibold heading-text hover:underline"
                        onClick={() => setLang(language.code)}
                    >
                        {language.label}
                    </button>
                ))}
        </div>
    )
}

export default LanguageSwitch
