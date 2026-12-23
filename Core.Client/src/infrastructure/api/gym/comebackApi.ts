import { call } from './call'
import type { GymSchema } from './call'

/** M10 Comeback: the rules. */

export type ComebackRuleDto = GymSchema<'ComebackRuleDto'>
export type SaveComebackRuleRequest = GymSchema<'SaveComebackRuleRequest'>
export async function apiGetComebackRules(): Promise<ComebackRuleDto[]> {
    return (await call('get', '/api/v1/comeback/rules')).items
}

export function apiCreateComebackRule(
    body: SaveComebackRuleRequest,
): Promise<ComebackRuleDto> {
    return call('post', '/api/v1/comeback/rules', { body })
}

export function apiUpdateComebackRule(
    id: string,
    body: SaveComebackRuleRequest,
): Promise<ComebackRuleDto> {
    return call('put', '/api/v1/comeback/rules/{id}', { params: { id }, body })
}
