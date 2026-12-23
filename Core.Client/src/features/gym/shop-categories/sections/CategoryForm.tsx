import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Switcher from '@/kit/ui/Switcher'
import { Form, FormItem } from '@/kit/ui/Form'
import type { CategoryFormProps, CategoryValues } from '../interfaces'

const schema = z.object({
    name: z.string().trim().min(1).max(100),
    sortOrder: z.number().int().min(0),
    isActive: z.boolean(),
})

const CategoryForm = ({
    item,
    isSubmitting,
    onSubmit,
    onCancel,
}: CategoryFormProps) => {
    const { t } = useTranslation()
    const {
        control,
        handleSubmit,
        reset,
        formState: { errors },
    } = useForm<CategoryValues>({
        resolver: zodResolver(schema),
        defaultValues: { name: '', sortOrder: 0, isActive: true },
    })

    useEffect(() => {
        reset({
            name: item?.name ?? '',
            sortOrder: item?.sortOrder ?? 0,
            isActive: item?.isActive ?? true,
        })
    }, [item, reset])

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            <FormItem
                label={t('gym.shop.name')}
                invalid={Boolean(errors.name)}
                errorMessage={t('gym.shop.required')}
            >
                <Controller
                    name="name"
                    control={control}
                    render={({ field }) => <Input {...field} />}
                />
            </FormItem>
            <FormItem
                label={t('gym.shop.sortOrder')}
                invalid={Boolean(errors.sortOrder)}
                errorMessage={t('gym.shop.wholeNumber')}
            >
                <Controller
                    name="sortOrder"
                    control={control}
                    render={({ field }) => (
                        <Input
                            type="number"
                            min={0}
                            value={field.value}
                            onChange={(e) =>
                                field.onChange(Number(e.target.value))
                            }
                        />
                    )}
                />
            </FormItem>
            {item && (
                <FormItem label={t('gym.shop.active')}>
                    <Controller
                        name="isActive"
                        control={control}
                        render={({ field }) => (
                            <Switcher
                                checked={field.value}
                                onChange={field.onChange}
                            />
                        )}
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
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.shop.save')}
                </Button>
            </div>
        </Form>
    )
}

export default CategoryForm
