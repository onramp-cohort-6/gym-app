import { useTranslation } from 'react-i18next'
import LanguageSwitch from '@/components/LanguageSwitch'
import { useDownload } from './hooks'
import AboutApp from './sections/AboutApp'
import Contact from './sections/Contact'
import GetApp from './sections/GetApp'

/** Public page: get the Android app, and contact details for gym owners. */
const Download = () => {
    const { t } = useTranslation()
    const { apkUrl, whatsAppHref, email } = useDownload()

    return (
        <main className="mx-auto flex w-full max-w-md flex-col gap-4 p-4">
            <LanguageSwitch className="justify-end" />
            <header className="text-center">
                <img src="/favicon.svg" alt="" className="mx-auto h-16 w-16" />
                <h2 className="mt-2">{t('download.title')}</h2>
            </header>
            <AboutApp />
            <GetApp apkUrl={apkUrl} />
            <Contact whatsAppHref={whatsAppHref} email={email} />
        </main>
    )
}

export default Download
