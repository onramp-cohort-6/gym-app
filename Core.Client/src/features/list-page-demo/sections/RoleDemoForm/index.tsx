import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { Form, FormItem } from '@/kit/ui/Form'
import type { RoleDemoFormProps, RoleDemoValues } from '../../interfaces'

const schema = z.object({
    name: z.string().trim().min(1, 'Name required').max(100),
    description: z.string().max(500),
    level: z.number().int().min(1),
})

const levelOptions = [
    { value: 1, label: 'Admin' },
    { value: 2, label: 'User' },
]

const RoleDemoForm = ({
    item,
    isSubmitting,
    onSubmit,
    onCancel,
}: RoleDemoFormProps) => {
    const {
        control,
        handleSubmit,
        reset,
        formState: { errors },
    } = useForm<RoleDemoValues>({
        resolver: zodResolver(schema),
        defaultValues: { name: '', description: '', level: 2 },
    })

    useEffect(() => {
        reset({
            name: item?.name ?? '',
            description: item?.description ?? '',
            level: item?.level ?? 2,
        })
    }, [item, reset])

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            <FormItem
                label="Name"
                invalid={Boolean(errors.name)}
                errorMessage={errors.name?.message}
            >
                <Controller
                    name="name"
                    control={control}
                    render={({ field }) => (
                        <Input placeholder="Role name" {...field} />
                    )}
                />
            </FormItem>
            <FormItem
                label="Description"
                invalid={Boolean(errors.description)}
                errorMessage={errors.description?.message}
            >
                <Controller
                    name="description"
                    control={control}
                    render={({ field }) => (
                        <Input
                            textArea
                            rows={3}
                            placeholder="Optional"
                            {...field}
                        />
                    )}
                />
            </FormItem>
            <FormItem label="Level">
                <Controller
                    name="level"
                    control={control}
                    render={({ field }) => (
                        <Select
                            options={levelOptions}
                            value={
                                levelOptions.find(
                                    (option) => option.value === field.value,
                                ) ?? {
                                    value: field.value,
                                    label: `Level ${field.value}`,
                                }
                            }
                            onChange={(option) =>
                                field.onChange(option?.value ?? 2)
                            }
                        />
                    )}
                />
            </FormItem>
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    variant="default"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    Cancel
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    Save
                </Button>
            </div>
        </Form>
    )
}

export default RoleDemoForm
