import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M2 Accounting: dues and payments of the session gym (staff side). Amounts are decimals with two places in the
 * gym's currency. Query dates (`from`, `to`) are gym-local `ddMMyyyy` strings; build them with `./dates`.
 */

export type DueStatus = GymSchema<'DueStatus'>
export type DueDto = GymSchema<'DueDto'>
export type PaymentDto = GymSchema<'PaymentDto'>
export type RecordPaymentRequest = GymSchema<'RecordPaymentRequest'>
export type ReceiptDto = GymSchema<'ReceiptDto'>

export type DuesQuery = GymQuery<'get', '/api/v1/dues'>
export type PaymentsQuery = GymQuery<'get', '/api/v1/payments'>

export function apiGetDues(
    query: DuesQuery = {},
): Promise<PagedResult<DueDto>> {
    return call('get', '/api/v1/dues', { query })
}

export function apiWaiveDue(id: string, reason: string): Promise<DueDto> {
    return call('post', '/api/v1/dues/{id}/waive', {
        params: { id },
        body: { reason },
    })
}

export function apiGetPayments(
    query: PaymentsQuery = {},
): Promise<PagedResult<PaymentDto>> {
    return call('get', '/api/v1/payments', { query })
}

/**
 * Records a payment. `idempotencyKey` is a client-made UUID: send the SAME key when retrying the same payment,
 * so a repeat returns the first result instead of recording it twice.
 */
export function apiRecordPayment(
    body: RecordPaymentRequest,
    idempotencyKey: string,
): Promise<PaymentDto> {
    return call('post', '/api/v1/payments', {
        body,
        headers: { 'Idempotency-Key': idempotencyKey },
    })
}

export function apiGetPaymentReceipt(id: string): Promise<ReceiptDto> {
    return call('get', '/api/v1/payments/{id}/receipt', { params: { id } })
}
