import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Spinner from '@/kit/ui/Spinner'
import Switcher from '@/kit/ui/Switcher'
import Upload from '@/kit/ui/Upload'
import { Form, FormItem } from '@/kit/ui/Form'
import useProductForm from '../hooks/useProductForm'
import type { ProductFormProps } from '../interfaces'

const NUMBER_FIELDS = [
    ['price', 'gym.shop.price'],
    ['pointsPrice', 'gym.shop.pointsPriceOptional'],
    ['maxPerReservation', 'gym.shop.maxPerReservation'],
    ['reservationValidHours', 'gym.shop.validHours'],
] as const

const SWITCHES = [
    ['memberMayCancel', 'gym.shop.memberMayCancel'],
    ['isActive', 'gym.shop.active'],
    ['trackStock', 'gym.shop.trackStock'],
] as const

const ProductForm = (props: ProductFormProps) => {
    const { categories, isSubmitting, onCancel } = props
    const { t } = useTranslation()
    const form = useProductForm(props)
    const { fields, errors } = form
    const options = categories.map((c) => ({ value: c.id, label: c.name }))

    if (form.isLoading) return <Spinner size={32} />
    if (form.loadFailed) return <p>{t('gym.shop.loadFailed')}</p>

    return (
        <Form
            onSubmit={(event) => {
                event.preventDefault()
                form.save()
            }}
        >
            <FormItem
                label={t('gym.shop.category')}
                invalid={Boolean(errors.categoryId)}
                errorMessage={errors.categoryId}
            >
                <Select
                    options={options}
                    value={
                        options.find((o) => o.value === fields.categoryId) ??
                        null
                    }
                    onChange={(o) => form.set('categoryId', o?.value ?? '')}
                />
            </FormItem>
            <FormItem
                label={t('gym.shop.name')}
                invalid={Boolean(errors.name)}
                errorMessage={errors.name}
            >
                <Input
                    value={fields.name}
                    onChange={(e) => form.set('name', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.shop.description')}>
                <Input
                    textArea
                    rows={3}
                    value={fields.description}
                    onChange={(e) => form.set('description', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.shop.photo')}>
                <div className="flex items-center gap-3">
                    <Upload
                        accept="image/jpeg,image/png,image/webp"
                        showList={false}
                        disabled={form.isUploading}
                        onChange={(files) => {
                            const file = files.at(-1)
                            if (file) form.pickPhoto(file)
                        }}
                    >
                        <Button type="button" loading={form.isUploading}>
                            {t('gym.shop.choosePhoto')}
                        </Button>
                    </Upload>
                    <span className="text-sm">
                        {form.photoName ||
                            (fields.mediaAssetId && t('gym.shop.hasPhoto'))}
                    </span>
                </div>
            </FormItem>
            {NUMBER_FIELDS.map(([key, label]) => (
                <FormItem
                    key={key}
                    label={t(label)}
                    invalid={Boolean(errors[key])}
                    errorMessage={errors[key]}
                >
                    <Input
                        inputMode="decimal"
                        value={fields[key]}
                        onChange={(e) => form.set(key, e.target.value)}
                    />
                </FormItem>
            ))}
            {SWITCHES.map(([key, label]) => (
                <FormItem key={key} label={t(label)}>
                    <Switcher
                        checked={fields[key]}
                        onChange={(checked) => form.set(key, checked)}
                    />
                </FormItem>
            ))}
            {fields.trackStock && (
                <FormItem
                    label={t('gym.shop.stockQuantity')}
                    invalid={Boolean(errors.stockQuantity)}
                    errorMessage={errors.stockQuantity}
                >
                    <Input
                        inputMode="numeric"
                        value={fields.stockQuantity}
                        onChange={(e) =>
                            form.set('stockQuantity', e.target.value)
                        }
                    />
                </FormItem>
            )}
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.shop.cancel')}
                </Button>
                <Button
                    type="submit"
                    variant="solid"
                    loading={isSubmitting}
                    disabled={form.isUploading}
                >
                    {t('gym.shop.save')}
                </Button>
            </div>
        </Form>
    )
}

export default ProductForm
