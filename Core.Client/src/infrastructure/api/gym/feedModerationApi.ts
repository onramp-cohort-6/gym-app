import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/** M7 Social feed, staff side: the moderation queue and hiding or restoring posts and comments. */

export type ModerationContentType = GymSchema<'ModerationContentType'>
export type ModeratedContentDto = GymSchema<'ModeratedContentDto'>
export type ModerationResultDto = GymSchema<'ModerationResultDto'>
export type HideContentRequest = GymSchema<'HideContentRequest'>
export type RestoreContentRequest = GymSchema<'RestoreContentRequest'>

export type ModeratedContentQuery = GymQuery<
    'get',
    '/api/v1/moderation/content'
>

export function apiGetModeratedContent(
    query: ModeratedContentQuery = {},
): Promise<PagedResult<ModeratedContentDto>> {
    return call('get', '/api/v1/moderation/content', { query })
}

export function apiHidePost(
    id: string,
    body: HideContentRequest,
): Promise<ModerationResultDto> {
    return call('post', '/api/v1/moderation/posts/{id}/hide', {
        params: { id },
        body,
    })
}

export function apiRestorePost(
    id: string,
    body: RestoreContentRequest,
): Promise<ModerationResultDto> {
    return call('post', '/api/v1/moderation/posts/{id}/restore', {
        params: { id },
        body,
    })
}

export function apiHideComment(
    id: string,
    body: HideContentRequest,
): Promise<ModerationResultDto> {
    return call('post', '/api/v1/moderation/comments/{id}/hide', {
        params: { id },
        body,
    })
}

export function apiRestoreComment(
    id: string,
    body: RestoreContentRequest,
): Promise<ModerationResultDto> {
    return call('post', '/api/v1/moderation/comments/{id}/restore', {
        params: { id },
        body,
    })
}
