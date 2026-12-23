import { useTranslation } from 'react-i18next'
import Input from '@/kit/ui/Input'
import type { UsageRangeProps } from '../interfaces'

const UsageRange = ({ from, to, onChange }: UsageRangeProps) => {
    const { t } = useTranslation()
    return (
        <div className="flex flex-wrap items-center gap-3">
            <label className="flex items-center gap-2 text-sm">
                {t('gym.aiUsage.from')}
                <Input
                    size="sm"
                    type="date"
                    value={from}
                    max={to || undefined}
                    onChange={(event) => onChange({ from: event.target.value })}
                />
            </label>
            <label className="flex items-center gap-2 text-sm">
                {t('gym.aiUsage.to')}
                <Input
                    size="sm"
                    type="date"
                    value={to}
                    min={from || undefined}
                    onChange={(event) => onChange({ to: event.target.value })}
                />
            </label>
        </div>
    )
}

export default UsageRange
