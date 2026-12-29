import useSWR from 'swr'
import { useTranslation } from 'react-i18next'
import { APK_URL } from '@/configs/download.config'
import { apiGetPublicContact } from '@/infrastructure/api/publicContactApi'
import type { DownloadState } from '../interfaces'

export const useDownload = (): DownloadState => {
    const { t } = useTranslation()
    const { data } = useSWR(
        'public-contact',
        async () => (await apiGetPublicContact()).data ?? null,
        { revalidateOnFocus: false, shouldRetryOnError: false },
    )

    return {
        apkUrl: APK_URL,
        whatsAppHref: data?.whatsApp
            ? `https://wa.me/${data.whatsApp}?text=${encodeURIComponent(t('download.whatsAppMessage'))}`
            : null,
        email: data?.email ?? null,
    }
}
