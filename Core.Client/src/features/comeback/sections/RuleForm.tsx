import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Switcher from '@/kit/ui/Switcher'
import { Form, FormItem } from '@/kit/ui/Form'
import useRuleForm from '../hooks/useRuleForm'
import type { RuleFormProps } from '../interfaces'

const NUMBER_FIELDS = [
    'inactiveDays',
    'minStreakWeeks',
    'lookbackDays',
    'cooldownDays',
    'holdoutPercent',
] as const

const RuleForm = (props: RuleFormProps) => {
    const { isSubmitting, onCancel } = props
    const { t } = useTranslation()
    const { fields, errors, set, save } = useRuleForm(props)

    return (
        <Form
            onSubmit={(event) => {
                event.preventDefault()
                save()
            }}
        >
            <FormItem
                label={t('comeback.rules.name')}
                invalid={Boolean(errors.name)}
                errorMessage={errors.name}
            >
                <Input
                    value={fields.name}
                    onChange={(e) => set('name', e.target.value)}
                />
            </FormItem>
            {NUMBER_FIELDS.map((key) => (
                <FormItem
                    key={key}
                    label={t(`comeback.rules.${key}`)}
                    invalid={Boolean(errors[key])}
                    errorMessage={errors[key]}
                >
                    <Input
                        inputMode="numeric"
                        value={fields[key]}
                        onChange={(e) => set(key, e.target.value)}
                    />
                </FormItem>
            ))}
            <FormItem
                label={t('comeback.rules.messageTemplate')}
                invalid={Boolean(errors.messageTemplate)}
                errorMessage={errors.messageTemplate}
            >
                <Input
                    textArea
                    rows={4}
                    dir="auto"
                    value={fields.messageTemplate}
                    onChange={(e) => set('messageTemplate', e.target.value)}
                />
            </FormItem>
            <FormItem label={t('comeback.rules.enabled')}>
                <Switcher
                    checked={fields.isEnabled}
                    onChange={(checked) => set('isEnabled', checked)}
                />
            </FormItem>
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('comeback.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('comeback.save')}
                </Button>
            </div>
        </Form>
    )
}

export default RuleForm
