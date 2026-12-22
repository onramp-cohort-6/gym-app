import type { CursorPage, CursorParams } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M5 Challenges: the staff side of the session gym's challenges (create, edit, publish, standings). Member
 * participation (join, leave) is not here. A cover image is a `mediaAssetId` from `./mediaApi`.
 */

export type ChallengeStatus = GymSchema<'ChallengeStatus'>
export type ChallengeListItemDto = GymSchema<'ChallengeListItemDto'>
export type ChallengeDto = GymSchema<'ChallengeDto'>
export type CreateChallengeRequest = GymSchema<'CreateChallengeRequest'>
export type UpdateChallengeRequest = GymSchema<'UpdateChallengeRequest'>
export type ChallengeStandingDto = GymSchema<'ChallengeStandingDto'>

export type ChallengesQuery = GymQuery<'get', '/api/v1/challenges'>

export async function apiGetChallenges(
    query: ChallengesQuery = {},
): Promise<ChallengeListItemDto[]> {
    const result = await call('get', '/api/v1/challenges', { query })
    return result.items
}

export function apiGetChallenge(id: string): Promise<ChallengeDto> {
    return call('get', '/api/v1/challenges/{id}', { params: { id } })
}

/** Creates a draft; members see it only after `apiPublishChallenge`. */
export function apiCreateChallenge(
    body: CreateChallengeRequest,
): Promise<ChallengeDto> {
    return call('post', '/api/v1/challenges', { body })
}

export function apiUpdateChallenge(
    id: string,
    body: UpdateChallengeRequest,
): Promise<ChallengeDto> {
    return call('put', '/api/v1/challenges/{id}', { params: { id }, body })
}

export function apiDeleteChallenge(id: string): Promise<void> {
    return call('delete', '/api/v1/challenges/{id}', { params: { id } })
}

export function apiPublishChallenge(id: string): Promise<ChallengeDto> {
    return call('post', '/api/v1/challenges/{id}/publish', { params: { id } })
}

export function apiGetChallengeStandings(
    id: string,
    page: CursorParams = {},
): Promise<CursorPage<ChallengeStandingDto>> {
    return call('get', '/api/v1/challenges/{id}/standings', {
        params: { id },
        query: page,
    })
}
