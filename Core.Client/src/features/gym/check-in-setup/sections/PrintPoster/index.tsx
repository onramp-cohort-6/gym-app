import { createPortal } from 'react-dom'
import { useTranslation } from 'react-i18next'
import { QRCodeSVG } from 'qrcode.react'
import type { PrintPosterProps } from '../../interfaces'

const PRINT_ONLY_POSTER = `@media print {
    body > *:not([data-print-poster]) { display: none !important; }
}`

/**
 * The sheet for the door. Hidden on screen; printing the page prints only this (it sits beside the app root,
 * so the menu and header can be hidden).
 */
const PrintPoster = ({ gymName, qrToken }: PrintPosterProps) => {
    const { t } = useTranslation()

    return createPortal(
        <div
            data-print-poster
            className="hidden flex-col items-center gap-8 bg-white pt-16 text-center text-black print:flex"
        >
            <style>{PRINT_ONLY_POSTER}</style>
            <h1 className="text-black">{gymName}</h1>
            <QRCodeSVG value={qrToken} size={420} marginSize={2} />
            <p className="text-2xl">{t('gym.checkIn.posterHint')}</p>
        </div>,
        document.body,
    )
}

export default PrintPoster
