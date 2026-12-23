import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { apiGetShopItem } from '@/infrastructure/api/gym/shopApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { uploadGymImage } from '@/utils/uploadGymImage'
import type { ShopItemDto } from '@/infrastructure/api/gym/shopApi'
import type {
    ProductFields,
    ProductFormProps,
    ProductFormState,
} from '../interfaces'

const EMPTY: ProductFields = {
    categoryId: '',
    name: '',
    description: '',
    mediaAssetId: null,
    price: '',
    pointsPrice: '',
    trackStock: false,
    stockQuantity: '',
    maxPerReservation: '1',
    reservationValidHours: '48',
    memberMayCancel: true,
    isActive: true,
}

const toFields = (item: ShopItemDto): ProductFields => ({
    categoryId: item.categoryId,
    name: item.name,
    description: item.description ?? '',
    mediaAssetId: item.mediaAssetId ?? null,
    price: String(item.price),
    pointsPrice: item.pointsPrice == null ? '' : String(item.pointsPrice),
    trackStock: item.trackStock,
    stockQuantity: item.stockQuantity == null ? '' : String(item.stockQuantity),
    maxPerReservation: String(item.maxPerReservation),
    reservationValidHours: String(item.reservationValidHours),
    memberMayCancel: item.memberMayCancel,
    isActive: item.isActive,
})

const isWhole = (text: string, min: number) =>
    /^\d+$/.test(text) && Number(text) >= min

export default function useProductForm({
    item,
    onSubmit,
}: ProductFormProps): ProductFormState {
    const { t } = useTranslation()
    const [fields, setFields] = useState<ProductFields>(EMPTY)
    const [errors, setErrors] = useState<ProductFormState['errors']>({})
    const [isLoading, setIsLoading] = useState(Boolean(item))
    const [loadFailed, setLoadFailed] = useState(false)
    const [isUploading, setIsUploading] = useState(false)
    const [photoName, setPhotoName] = useState('')

    // The list row has only some of the fields, so editing reads the whole product first.
    useEffect(() => {
        if (!item) return
        let cancelled = false
        apiGetShopItem(item.id)
            .then((full) => !cancelled && setFields(toFields(full)))
            .catch(() => !cancelled && setLoadFailed(true))
            .finally(() => !cancelled && setIsLoading(false))
        return () => {
            cancelled = true
        }
    }, [item])

    const set: ProductFormState['set'] = (key, value) =>
        setFields((current) => ({ ...current, [key]: value }))

    const pickPhoto = async (file: File) => {
        setIsUploading(true)
        try {
            set('mediaAssetId', await uploadGymImage(file))
            setPhotoName(file.name)
        } catch (error) {
            showApiErrorToast(error, t('gym.shop.photoFailed'))
        } finally {
            setIsUploading(false)
        }
    }

    const save = () => {
        const found: ProductFormState['errors'] = {}
        if (!fields.categoryId) found.categoryId = t('gym.shop.required')
        if (!fields.name.trim()) found.name = t('gym.shop.required')
        if (!(fields.price.trim() !== '' && Number(fields.price) >= 0)) {
            found.price = t('gym.shop.amount')
        }
        if (fields.pointsPrice && !isWhole(fields.pointsPrice, 1)) {
            found.pointsPrice = t('gym.shop.wholeNumber')
        }
        if (fields.trackStock && !isWhole(fields.stockQuantity, 0)) {
            found.stockQuantity = t('gym.shop.wholeNumber')
        }
        if (!isWhole(fields.maxPerReservation, 1)) {
            found.maxPerReservation = t('gym.shop.wholeNumber')
        }
        if (!isWhole(fields.reservationValidHours, 1)) {
            found.reservationValidHours = t('gym.shop.wholeNumber')
        }
        setErrors(found)
        if (Object.keys(found).length > 0) return

        void onSubmit({
            categoryId: fields.categoryId,
            name: fields.name.trim(),
            description: fields.description.trim() || null,
            mediaAssetId: fields.mediaAssetId,
            price: Number(fields.price),
            pointsPrice: fields.pointsPrice ? Number(fields.pointsPrice) : null,
            trackStock: fields.trackStock,
            stockQuantity: fields.trackStock
                ? Number(fields.stockQuantity)
                : null,
            maxPerReservation: Number(fields.maxPerReservation),
            reservationValidHours: Number(fields.reservationValidHours),
            memberMayCancel: fields.memberMayCancel,
            isActive: fields.isActive,
        })
    }

    return {
        fields,
        errors,
        isLoading,
        loadFailed,
        isUploading,
        photoName,
        set,
        pickPhoto: (file) => void pickPhoto(file),
        save,
    }
}
