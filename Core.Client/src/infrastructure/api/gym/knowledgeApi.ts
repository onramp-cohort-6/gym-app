import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M11 AI, knowledge base: the documents the gym assistant answers from (staff side). A PDF is a `mediaAssetId`
 * from `./mediaApi`.
 */

export type KnowledgeDocumentStatus = GymSchema<'KnowledgeDocumentStatus'>
export type KnowledgeDocumentRowDto = GymSchema<'KnowledgeDocumentRowDto'>
export type KnowledgeDocumentDto = GymSchema<'KnowledgeDocumentDto'>
export type CreateKnowledgeDocumentRequest =
    GymSchema<'CreateKnowledgeDocumentRequest'>
export type UpdateKnowledgeDocumentRequest =
    GymSchema<'UpdateKnowledgeDocumentRequest'>
export type KnowledgeReindexDto = GymSchema<'KnowledgeReindexDto'>
export type KnowledgeSearchHitDto = GymSchema<'KnowledgeSearchHitDto'>

export type KnowledgeDocumentsQuery = GymQuery<
    'get',
    '/api/v1/knowledge/documents'
>

export function apiGetKnowledgeDocuments(
    query: KnowledgeDocumentsQuery = {},
): Promise<PagedResult<KnowledgeDocumentRowDto>> {
    return call('get', '/api/v1/knowledge/documents', { query })
}

export function apiGetKnowledgeDocument(
    id: string,
): Promise<KnowledgeDocumentDto> {
    return call('get', '/api/v1/knowledge/documents/{id}', { params: { id } })
}

export function apiCreateKnowledgeDocument(
    body: CreateKnowledgeDocumentRequest,
): Promise<KnowledgeDocumentDto> {
    return call('post', '/api/v1/knowledge/documents', { body })
}

export function apiUpdateKnowledgeDocument(
    id: string,
    body: UpdateKnowledgeDocumentRequest,
): Promise<KnowledgeDocumentDto> {
    return call('put', '/api/v1/knowledge/documents/{id}', {
        params: { id },
        body,
    })
}

export function apiDeleteKnowledgeDocument(id: string): Promise<void> {
    return call('delete', '/api/v1/knowledge/documents/{id}', {
        params: { id },
    })
}

export function apiReindexKnowledgeDocument(
    id: string,
): Promise<KnowledgeReindexDto> {
    return call('post', '/api/v1/knowledge/documents/{id}/reindex', {
        params: { id },
    })
}

/** Tries a question against the knowledge base, to check what the assistant would find. */
export async function apiSearchKnowledge(
    query: string,
    take: number | null = null,
): Promise<KnowledgeSearchHitDto[]> {
    const result = await call('post', '/api/v1/knowledge/search', {
        body: { query, take },
    })
    return result.items
}
