import {
    apiCreateMediaUpload,
    apiGetMediaStatus,
    apiMarkMediaUploaded,
    apiPutMediaFile,
} from '@/infrastructure/api/gym/mediaApi'

// The server's default (`Media:MaxDocumentBytes`); it re-checks it.
export const MAX_PDF_BYTES = 10 * 1024 * 1024
export const PDF_TYPE = 'application/pdf'

const CHECK_EVERY_MS = 2_000
const MAX_CHECKS = 30

/** Looks at the first bytes, as the server does, so a renamed file is refused before anything is created. */
export async function isPdf(file: File): Promise<boolean> {
    return (await file.slice(0, 5).text()) === '%PDF-'
}

/**
 * Uploads a PDF as it is and returns its media asset id. A document can only be made from a checked file, so this
 * waits for the check to end. If it ends badly or takes too long, creating the document says why.
 */
export async function uploadPdf(file: File): Promise<string> {
    const upload = await apiCreateMediaUpload({
        kind: 'Document',
        mimeType: PDF_TYPE,
        sizeBytes: file.size,
        width: 0,
        height: 0,
    })
    await apiPutMediaFile(upload, file)
    let { status } = await apiMarkMediaUploaded(upload.id)
    for (
        let check = 0;
        check < MAX_CHECKS && status !== 'Ready' && status !== 'Failed';
        check++
    ) {
        await new Promise((resolve) => setTimeout(resolve, CHECK_EVERY_MS))
        status = (await apiGetMediaStatus(upload.id)).status
    }
    return upload.id
}
