import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { Form, FormItem } from '@/kit/ui/Form'
import { formatTimestamp, parseTimestamp } from '@/infrastructure/api/gym/dates'
import type { WindowFields, WindowFormProps } from '../interfaces'

const toInput = (value: string) => {
    const date = parseTimestamp(value)
    const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
    return local.toISOString().slice(0, 16)
}

const WindowForm = ({
    item,
    isSubmitting,
    onSubmit,
    onCancel,
}: WindowFormProps) => {
    const { t } = useTranslation()
    // The drawer mounts the form afresh each time it opens, so the row is read once.
    const [fields, setFields] = useState<WindowFields>(() => ({
        name: item?.name ?? '',
        startsAt: item ? toInput(item.startsAt) : '',
        endsAt: item ? toInput(item.endsAt) : '',
        multiplier: String(item?.multiplier ?? 2),
    }))
    const [error, setError] = useState('')

    const set = (key: keyof WindowFields, value: string) =>
        setFields((current) => ({ ...current, [key]: value }))

    const save = () => {
        const { name, startsAt, endsAt, multiplier } = fields
        if (!name.trim() || !startsAt || !endsAt) {
            return setError(t('gym.points.allRequired'))
        }
        if (new Date(endsAt) <= new Date(startsAt)) {
            return setError(t('gym.points.endAfterStart'))
        }
        if (!/^\d+$/.test(multiplier) || Number(multiplier) < 2) {
            return setError(t('gym.points.multiplierRule'))
        }
        setError('')
        void onSubmit({
            name: name.trim(),
            startsAt: formatTimestamp(new Date(startsAt)),
            endsAt: formatTimestamp(new Date(endsAt)),
            multiplier: Number(multiplier),
        })
    }

    return (
        <Form
            onSubmit={(event) => {
                event.preventDefault()
                save()
            }}
        >
            <FormItem label={t('gym.points.name')}>
                <Input
                    value={fields.name}
                    onChange={(e) => set('name', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.points.starts')}>
                <Input
                    type="datetime-local"
                    value={fields.startsAt}
                    onChange={(e) => set('startsAt', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.points.ends')}>
                <Input
                    type="datetime-local"
                    value={fields.endsAt}
                    onChange={(e) => set('endsAt', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.points.multiplier')}>
                <Input
                    inputMode="numeric"
                    value={fields.multiplier}
                    onChange={(e) => set('multiplier', e.target.value)}
                />
            </FormItem>
            {error && (
                <p role="alert" className="text-error">
                    {error}
                </p>
            )}
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.points.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.points.save')}
                </Button>
            </div>
        </Form>
    )
}

export default WindowForm
