import { call } from './call'
import type { GymSchema } from './call'

/**
 * M6 Gym shop, staff side: categories. Every route is a contract stub for now
 * (sample data in development, `NotImplementedError` otherwise). Categories are switched off
 * with `isActive`, never deleted.
 */

export type ShopCategoryDto = GymSchema<'ShopCategoryDto'>
export type CreateShopCategoryRequest = GymSchema<'CreateShopCategoryRequest'>
export type UpdateShopCategoryRequest = GymSchema<'UpdateShopCategoryRequest'>

export async function apiGetShopCategories(): Promise<ShopCategoryDto[]> {
    const result = await call('get', '/api/v1/shop/categories')
    return result.items
}

export function apiCreateShopCategory(
    body: CreateShopCategoryRequest,
): Promise<ShopCategoryDto> {
    return call('post', '/api/v1/shop/categories', { body })
}

export function apiUpdateShopCategory(
    id: string,
    body: UpdateShopCategoryRequest,
): Promise<ShopCategoryDto> {
    return call('put', '/api/v1/shop/categories/{id}', {
        params: { id },
        body,
    })
}
