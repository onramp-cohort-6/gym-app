import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import dayjs from 'dayjs'
import arSa from 'dayjs/locale/ar-sa'
import en from './lang/en.json'
import ar from './lang/ar.json'
import appConfig from '@/configs/app.config'

const resources = {
    en: {
        translation: en,
    },
    ar: {
        translation: ar,
    },
}

// dayjs's own 'ar' writes Eastern Arabic digits; 'ar-sa' keeps Western digits, as the mobile app
// does. Registered as 'ar' so the kit date pickers, which pass the app language, resolve it too.
dayjs.locale({ ...arSa, name: 'ar' }, undefined, true)

i18n.use(initReactI18next).init({
    resources,
    fallbackLng: appConfig.locale,
    lng: appConfig.locale,
    interpolation: {
        escapeValue: false,
    },
})

export default i18n
