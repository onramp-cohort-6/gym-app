import {
    apiCreateMediaUpload,
    apiMarkMediaUploaded,
    apiPutMediaFile,
} from '@/infrastructure/api/gym/mediaApi'

// The server's defaults (`Media:*`); it re-checks them.
const MAX_WIDTH = 1080
const MAX_HEIGHT = 1440

async function shrink(file: File) {
    const image = await createImageBitmap(file)
    const scale = Math.min(
        1,
        MAX_WIDTH / image.width,
        MAX_HEIGHT / image.height,
    )
    const width = Math.round(image.width * scale)
    const height = Math.round(image.height * scale)
    if (scale === 1) return { blob: file as Blob, width, height }

    const canvas = document.createElement('canvas')
    canvas.width = width
    canvas.height = height
    canvas.getContext('2d')?.drawImage(image, 0, 0, width, height)
    const blob = await new Promise<Blob | null>((resolve) =>
        canvas.toBlob(resolve, 'image/webp', 0.9),
    )
    if (!blob) throw new Error('Could not resize the image.')
    return { blob, width, height }
}

/** Uploads one image for a gym feature and returns its media asset id. */
export async function uploadGymImage(file: File): Promise<string> {
    const { blob, width, height } = await shrink(file)
    const upload = await apiCreateMediaUpload({
        kind: 'Image',
        mimeType: blob.type,
        sizeBytes: blob.size,
        width,
        height,
    })
    await apiPutMediaFile(upload, blob)
    await apiMarkMediaUploaded(upload.id)
    return upload.id
}
