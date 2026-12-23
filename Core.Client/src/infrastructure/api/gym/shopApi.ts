import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M6 Gym shop, staff side: categories, products and reservations. Every route is a contract stub for now
 * (sample data in development, `NotImplementedError` otherwise). Categories and products are switched off
 * with `isActive`, never deleted.
 */

export type ShopCategoryDto = GymSchema<'ShopCategoryDto'>
export type CreateShopCategoryRequest = GymSchema<'CreateShopCategoryRequest'>
export type UpdateShopCategoryRequest = GymSchema<'UpdateShopCategoryRequest'>
export type ShopItemRowDto = GymSchema<'ShopItemRowDto'>
export type ShopItemDto = GymSchema<'ShopItemDto'>
export type SaveShopItemRequest = GymSchema<'SaveShopItemRequest'>

export type ReservationStatus = GymSchema<'ReservationStatus'>
export type StaffReservationDto = GymSchema<'StaffReservationDto'>

export type ShopItemsQuery = GymQuery<'get', '/api/v1/shop/items'>
export type ReservationsQuery = GymQuery<'get', '/api/v1/shop/reservations'>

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

export function apiGetShopItems(
    query: ShopItemsQuery = {},
): Promise<PagedResult<ShopItemRowDto>> {
    return call('get', '/api/v1/shop/items', { query })
}

export function apiGetShopItem(id: string): Promise<ShopItemDto> {
    return call('get', '/api/v1/shop/items/{id}', { params: { id } })
}

export function apiCreateShopItem(
    body: SaveShopItemRequest,
): Promise<ShopItemDto> {
    return call('post', '/api/v1/shop/items', { body })
}

export function apiUpdateShopItem(
    id: string,
    body: SaveShopItemRequest,
): Promise<ShopItemDto> {
    return call('put', '/api/v1/shop/items/{id}', { params: { id }, body })
}

export function apiGetShopReservations(
    query: ReservationsQuery = {},
): Promise<PagedResult<StaffReservationDto>> {
    return call('get', '/api/v1/shop/reservations', { query })
}

/** Hands the item over at the counter. */
export async function apiFulfilReservation(id: string): Promise<void> {
    await call('post', '/api/v1/shop/reservations/{id}/fulfil', {
        params: { id },
    })
}

/** Points paid are returned to the member. */
export async function apiCancelReservation(id: string): Promise<void> {
    await call('post', '/api/v1/shop/reservations/{id}/cancel', {
        params: { id },
    })
}
