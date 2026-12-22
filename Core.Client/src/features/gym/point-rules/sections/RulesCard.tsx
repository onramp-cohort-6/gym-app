import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Input from '@/kit/ui/Input'
import Spinner from '@/kit/ui/Spinner'
import Switcher from '@/kit/ui/Switcher'
import type { RulesCardProps } from '../interfaces'

/** Each rule: on or off, and how many points it gives. */
const RulesCard = ({ rules }: RulesCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <h5 className="mb-4">{t('gym.points.rulesTitle')}</h5>
            {rules.isLoading && <Spinner size={32} />}
            {rules.loadFailed && <p>{t('gym.points.loadFailed')}</p>}
            {rules.rules.map((rule) => (
                <form
                    key={rule.code}
                    className="flex flex-wrap items-center gap-3 py-2"
                    onSubmit={(event) => {
                        event.preventDefault()
                        rules.saveAmount(rule.code)
                    }}
                >
                    <Switcher
                        checked={rule.isEnabled}
                        isLoading={rule.isSaving}
                        aria-label={rule.code}
                        onChange={(checked) =>
                            rules.setEnabled(rule.code, checked)
                        }
                    />
                    <span className="min-w-48 flex-1">
                        {t(`gym.points.rules.${rule.code}`, {
                            defaultValue: rule.code,
                        })}
                    </span>
                    <Input
                        className="w-28"
                        size="sm"
                        inputMode="numeric"
                        aria-label={t('gym.points.points')}
                        value={rule.draft}
                        onChange={(event) =>
                            rules.setDraft(rule.code, event.target.value)
                        }
                    />
                    <Button
                        size="sm"
                        type="submit"
                        disabled={
                            rule.isSaving ||
                            rule.draft === String(rule.points) ||
                            !/^\d+$/.test(rule.draft)
                        }
                    >
                        {t('gym.points.save')}
                    </Button>
                </form>
            ))}
        </Card>
    )
}

export default RulesCard
