export interface DownloadState {
    apkUrl: string
    /** Null while loading, on error, or when the server has none: the button is then hidden. */
    whatsAppHref: string | null
    email: string | null
}

export type ContactSectionProps = Pick<DownloadState, 'whatsAppHref' | 'email'>

export type GetAppSectionProps = Pick<DownloadState, 'apkUrl'>
