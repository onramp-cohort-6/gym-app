import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Spinner from '@/kit/ui/Spinner'
import Upload from '@/kit/ui/Upload'
import { Form, FormItem } from '@/kit/ui/Form'
import useChallengeForm from '../hooks/useChallengeForm'
import type { ChallengeFormProps } from '../interfaces'

const DATES = [
    ['startsAt', 'gym.challenges.starts'],
    ['endsAt', 'gym.challenges.ends'],
] as const

const ChallengeForm = (props: ChallengeFormProps) => {
    const { isSubmitting, onCancel } = props
    const { t } = useTranslation()
    const form = useChallengeForm(props)
    const { fields, errors, isLocked } = form

    if (form.isLoading) return <Spinner size={32} />
    if (form.loadFailed) return <p>{t('gym.challenges.loadFailed')}</p>

    return (
        <Form
            onSubmit={(event) => {
                event.preventDefault()
                form.save()
            }}
        >
            <p className="mb-4">
                {t(
                    isLocked
                        ? 'gym.challenges.lockedNote'
                        : 'gym.challenges.goalNote',
                )}
            </p>
            <FormItem
                label={t('gym.challenges.name')}
                invalid={Boolean(errors.title)}
                errorMessage={errors.title}
            >
                <Input
                    value={fields.title}
                    onChange={(e) => form.set('title', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.challenges.description')}>
                <Input
                    textArea
                    rows={3}
                    value={fields.description}
                    onChange={(e) => form.set('description', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('gym.challenges.cover')}>
                <div className="flex items-center gap-3">
                    <Upload
                        accept="image/jpeg,image/png,image/webp"
                        showList={false}
                        disabled={form.isUploading}
                        onChange={(files) => {
                            const file = files.at(-1)
                            if (file) form.pickCover(file)
                        }}
                    >
                        <Button type="button" loading={form.isUploading}>
                            {t('gym.challenges.chooseCover')}
                        </Button>
                    </Upload>
                    <span className="text-sm">
                        {form.coverName ||
                            (fields.coverMediaAssetId &&
                                t('gym.challenges.hasCover'))}
                    </span>
                </div>
            </FormItem>
            {DATES.map(([key, label]) => (
                <FormItem
                    key={key}
                    label={t(label)}
                    invalid={Boolean(errors[key])}
                    errorMessage={errors[key]}
                >
                    <Input
                        type="datetime-local"
                        disabled={isLocked}
                        value={fields[key]}
                        onChange={(e) => form.set(key, e.target.value)}
                    />
                </FormItem>
            ))}
            {fields.rewards.map((points, index) => (
                <FormItem
                    key={index}
                    label={t('gym.challenges.reward', { rank: index + 1 })}
                    invalid={Boolean(errors.rewards?.[index])}
                    errorMessage={errors.rewards?.[index]}
                >
                    <Input
                        inputMode="numeric"
                        disabled={isLocked}
                        value={points}
                        onChange={(e) => form.setReward(index, e.target.value)}
                    />
                </FormItem>
            ))}
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.challenges.cancel')}
                </Button>
                <Button
                    type="submit"
                    variant="solid"
                    loading={isSubmitting}
                    disabled={form.isUploading}
                >
                    {t('gym.challenges.save')}
                </Button>
            </div>
        </Form>
    )
}

export default ChallengeForm
