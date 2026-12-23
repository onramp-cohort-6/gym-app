import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Spinner from '@/kit/ui/Spinner'
import Switcher from '@/kit/ui/Switcher'
import { Form, FormItem } from '@/kit/ui/Form'
import type { ServiceFormProps, ServiceFormValues } from '../../interfaces'

const EMPTY: ServiceFormValues = {
    name: '',
    kind: 'Class',
    description: '',
    durationMinutes: '60',
    defaultCapacity: '10',
    price: '',
    requiresCoach: true,
    requiresApproval: false,
    isActive: true,
}

const isWholeFrom1 = (value: string) => /^[1-9]\d*$/.test(value)

/** Error messages are locale keys, translated where they are shown. */
const schema = z.object({
    name: z
        .string()
        .trim()
        .min(1, 'gymServices.errors.name')
        .max(100, 'gymServices.errors.nameLong'),
    kind: z.enum(['Class', 'Personal']),
    description: z.string().max(1000, 'gymServices.errors.descriptionLong'),
    durationMinutes: z
        .string()
        .refine(
            (v) => isWholeFrom1(v) && Number(v) <= 1440,
            'gymServices.errors.duration',
        ),
    defaultCapacity: z
        .string()
        .refine(isWholeFrom1, 'gymServices.errors.capacity'),
    price: z
        .string()
        .trim()
        .regex(/^(\d+(\.\d{1,2})?)?$/, 'gymServices.errors.price'),
    requiresCoach: z.boolean(),
    requiresApproval: z.boolean(),
    isActive: z.boolean(),
})

const TEXT_FIELDS = [
    { name: 'durationMinutes', label: 'gymServices.durationMinutes' },
    { name: 'defaultCapacity', label: 'gymServices.capacity' },
    { name: 'price', label: 'gymServices.price' },
] as const

const SWITCHES = [
    { name: 'requiresApproval', label: 'gymServices.requiresApproval' },
    { name: 'requiresCoach', label: 'gymServices.requiresCoach' },
    { name: 'isActive', label: 'gymServices.active' },
] as const

const ServiceForm = ({
    item,
    detail,
    isSubmitting,
    onSubmit,
    onCancel,
}: ServiceFormProps) => {
    const { t } = useTranslation()
    const {
        control,
        handleSubmit,
        reset,
        formState: { errors },
    } = useForm<ServiceFormValues>({
        resolver: zodResolver(schema),
        defaultValues: EMPTY,
    })
    const { service } = detail

    useEffect(() => {
        reset(
            service
                ? {
                      name: service.name,
                      kind: service.kind,
                      description: service.description ?? '',
                      durationMinutes: String(service.durationMinutes),
                      defaultCapacity: String(service.defaultCapacity),
                      price:
                          service.price === null ? '' : String(service.price),
                      requiresCoach: service.requiresCoach,
                      requiresApproval: service.requiresApproval,
                      isActive: service.isActive,
                  }
                : EMPTY,
        )
    }, [service, reset])

    // Editing without the full service would save defaults over real values, so the form waits for it.
    if (item && detail.hasFailed) {
        return (
            <Alert showIcon type="danger" title={t('gymServices.detailFailed')}>
                <Button size="sm" onClick={detail.retry}>
                    {t('gymServices.retry')}
                </Button>
            </Alert>
        )
    }
    if (item && !service) {
        return <Spinner className="mx-auto" size={32} />
    }

    const errorText = (key?: string) => (key ? t(key) : undefined)
    const kindOptions = (['Class', 'Personal'] as const).map((value) => ({
        value,
        label: t(`gymServices.kinds.${value}`),
    }))

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            <FormItem
                label={t('gymServices.name')}
                invalid={Boolean(errors.name)}
                errorMessage={errorText(errors.name?.message)}
            >
                <Controller
                    name="name"
                    control={control}
                    render={({ field }) => <Input {...field} />}
                />
            </FormItem>
            <FormItem label={t('gymServices.kind')}>
                <Controller
                    name="kind"
                    control={control}
                    render={({ field }) => (
                        <Select
                            options={kindOptions}
                            value={kindOptions.find(
                                (option) => option.value === field.value,
                            )}
                            onChange={(option) =>
                                field.onChange(option?.value ?? 'Class')
                            }
                        />
                    )}
                />
            </FormItem>
            <FormItem
                label={t('gymServices.description')}
                invalid={Boolean(errors.description)}
                errorMessage={errorText(errors.description?.message)}
            >
                <Controller
                    name="description"
                    control={control}
                    render={({ field }) => (
                        <Input textArea rows={3} {...field} />
                    )}
                />
            </FormItem>
            {TEXT_FIELDS.map(({ name, label }) => (
                <FormItem
                    key={name}
                    label={t(label)}
                    invalid={Boolean(errors[name])}
                    errorMessage={errorText(errors[name]?.message)}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Input
                                inputMode="decimal"
                                placeholder={
                                    name === 'price'
                                        ? t('gymServices.priceHint')
                                        : undefined
                                }
                                {...field}
                            />
                        )}
                    />
                </FormItem>
            ))}
            {SWITCHES.map(({ name, label }) => (
                <FormItem key={name} label={t(label)}>
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Switcher
                                checked={field.value}
                                onChange={(checked) => field.onChange(checked)}
                            />
                        )}
                    />
                </FormItem>
            ))}
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    variant="default"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gymServices.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gymServices.save')}
                </Button>
            </div>
        </Form>
    )
}

export default ServiceForm
