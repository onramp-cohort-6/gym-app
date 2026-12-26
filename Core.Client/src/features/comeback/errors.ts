import { ApiError } from '@/core'
import type { TFunction } from 'i18next'

const ERROR_KEYS: Record<string, string> = {
    'Comeback.InvalidRule': 'comeback.errors.invalidRule',
    'Comeback.RuleNotFound': 'comeback.errors.ruleNotFound',
    'ComebackCase.NotFound': 'comeback.errors.caseNotFound',
    'Comeback.CaseNotPending': 'comeback.errors.caseNotPending',
}

/** The same error with our own text for the Comeback codes; anything else is returned unchanged. */
export function translateComebackError(error: unknown, t: TFunction): unknown {
    if (!(error instanceof ApiError) || !error.code) return error
    const key = ERROR_KEYS[error.code]
    return key
        ? new ApiError(t(key), error.status, error.errors, error.code)
        : error
}
