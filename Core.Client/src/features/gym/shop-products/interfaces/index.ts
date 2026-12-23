import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    SaveShopItemRequest,
    ShopCategoryDto,
    ShopItemRowDto,
} from '@/infrastructure/api/gym/shopApi'

export type ProductFilters = { categoryId: string }

export interface ShopProductsState {
    state: ListPageState<ShopItemRowDto, SaveShopItemRequest, ProductFilters>
    columns: ColumnDef<ShopItemRowDto>[]
    categories: ShopCategoryDto[]
    unavailable: boolean
}

export interface ProductFormProps {
    item: ShopItemRowDto | null
    categories: ShopCategoryDto[]
    isSubmitting: boolean
    onSubmit: (values: SaveShopItemRequest) => Promise<boolean>
    onCancel: () => void
}

export interface CategoryFilterProps {
    value: string
    categories: ShopCategoryDto[]
    onChange: (categoryId: string) => void
}

/** The form's fields. Number inputs stay text until saved, so an empty box stays empty. */
export interface ProductFields {
    categoryId: string
    name: string
    description: string
    mediaAssetId: string | null
    price: string
    pointsPrice: string
    trackStock: boolean
    stockQuantity: string
    maxPerReservation: string
    reservationValidHours: string
    memberMayCancel: boolean
    isActive: boolean
}

export interface ProductFormState {
    fields: ProductFields
    errors: Partial<Record<keyof ProductFields, string>>
    isLoading: boolean
    loadFailed: boolean
    isUploading: boolean
    photoName: string
    set: <K extends keyof ProductFields>(
        key: K,
        value: ProductFields[K],
    ) => void
    pickPhoto: (file: File) => void
    save: () => void
}
