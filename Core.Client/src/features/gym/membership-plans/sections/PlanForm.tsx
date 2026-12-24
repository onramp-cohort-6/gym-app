import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { Form, FormItem } from '@/kit/ui/Form'
import type { PlanFormProps, PlanFormValues } from '../interfaces'

const schema = z.object({
    name: z.string().trim().min(1).max(100),
    description: z.string().trim(),
    durationDays: z.string().regex(/^[1-9]\d{0,4}$/),
    price: z.string().regex(/^\d{1,9}(\.\d{1,2})?$/),
    sortOrder: z.string().regex(/^\d{1,6}$/),
})

const PlanForm = ({
    item,
    currency,
    isSubmitting,
    onSubmit,
    onCancel,
}: PlanFormProps) => {
    const { t } = useTranslation()
    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<PlanFormValues>({
        resolver: zodResolver(schema),
        defaultValues: {
            name: item?.name ?? '',
            description: item?.description ?? '',
            durationDays: String(item?.durationDays ?? 30),
            price: item ? String(item.price) : '',
            sortOrder: String(item?.sortOrder ?? 0),
        },
    })

    const save = (values: PlanFormValues) =>
        void onSubmit({
            name: values.name,
            description: values.description || null,
            durationDays: Number(values.durationDays),
            price: Number(values.price),
            sortOrder: Number(values.sortOrder),
        })

    const numbers = [
        ['durationDays', t('gym.plans.durationDays'), 1, 1],
        [
            'price',
            currency
                ? `${t('gym.plans.price')} (${currency})`
                : t('gym.plans.price'),
            0,
            0.01,
        ],
        ['sortOrder', t('gym.plans.sortOrder'), 0, 1],
    ] as const

    return (
        // The messages below are ours; the browser's own number checks would block the form first.
        <Form noValidate onSubmit={handleSubmit(save)}>
            <FormItem
                label={t('gym.plans.name')}
                invalid={Boolean(errors.name)}
                errorMessage={t('gym.plans.nameError')}
            >
                <Controller
                    name="name"
                    control={control}
                    render={({ field }) => <Input {...field} />}
                />
            </FormItem>
            <FormItem label={t('gym.plans.description')}>
                <Controller
                    name="description"
                    control={control}
                    render={({ field }) => <Input {...field} textArea />}
                />
            </FormItem>
            {numbers.map(([name, label, min, step]) => (
                <FormItem
                    key={name}
                    label={label}
                    invalid={Boolean(errors[name])}
                    errorMessage={t(`gym.plans.${name}Error`)}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Input
                                {...field}
                                type="number"
                                min={min}
                                step={step}
                            />
                        )}
                    />
                </FormItem>
            ))}
            {item && <p>{t('gym.plans.priceNote')}</p>}
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.plans.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.plans.save')}
                </Button>
            </div>
        </Form>
    )
}

export default PlanForm
