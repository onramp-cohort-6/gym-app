import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type { ShopCategoryDto } from '@/infrastructure/api/gym/shopApi'

export interface CategoryValues {
    name: string
    sortOrder: number
    isActive: boolean
}

export interface ShopCategoriesState {
    state: ListPageState<ShopCategoryDto, CategoryValues>
    columns: ColumnDef<ShopCategoryDto>[]
    unavailable: boolean
}

export interface CategoryFormProps {
    item: ShopCategoryDto | null
    isSubmitting: boolean
    onSubmit: (values: CategoryValues) => Promise<boolean>
    onCancel: () => void
}
