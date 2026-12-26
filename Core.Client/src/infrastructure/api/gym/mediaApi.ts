import { call } from './call'
import type { GymSchema } from './call'

/**
 * Media uploads (M7, used by posts, challenge covers and knowledge PDFs). The file never passes through the API:
 * `apiCreateMediaUpload` returns a presigned URL and the headers to send, the browser PUTs the file there, then
 * `apiMarkMediaUploaded` lets the server check it. Needs R2 storage on the server (409 `Media.StorageNotConfigured`
 * otherwise). Only the uploader can mark or read an asset.
 */

export type MediaKind = GymSchema<'MediaKind'>
export type CreateMediaUploadRequest = GymSchema<'CreateMediaUploadCommand'>
export type MediaUploadDto = GymSchema<'MediaUploadDto'>
export type MediaStatusDto = GymSchema<'MediaStatusDto'>

export function apiCreateMediaUpload(
    body: CreateMediaUploadRequest,
): Promise<MediaUploadDto> {
    return call('post', '/api/v1/Media/uploads', { body })
}

export function apiMarkMediaUploaded(id: string): Promise<MediaStatusDto> {
    return call('post', '/api/v1/Media/{id}/uploaded', { params: { id } })
}

export function apiGetMediaStatus(id: string): Promise<MediaStatusDto> {
    return call('get', '/api/v1/Media/{id}', { params: { id } })
}

/** Sends the file to the presigned URL `apiCreateMediaUpload` returned (the storage, not our API). */
export async function apiPutMediaFile(
    upload: MediaUploadDto,
    file: Blob,
): Promise<void> {
    const response = await fetch(upload.uploadUrl, {
        method: 'PUT',
        headers: upload.headers,
        body: file,
    })
    if (!response.ok) throw new Error(`Upload failed (${response.status}).`)
}
