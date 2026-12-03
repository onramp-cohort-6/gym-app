import { useTranslation } from 'react-i18next'
import { Alert, Button, DatePicker, Input } from '@/kit/ui'
import PeriodSelect from '@/components/PeriodSelect'
import useJobsHeaderSection from '@/features/jobs/sections/JobsHeaderSection/hooks'
import type { JobsHeaderSectionProps } from '@/features/jobs/sections/JobsHeaderSection/interfaces'
import LedgerChipSelect from '@/components/ledger/LedgerChipSelect'
import LedgerInfoTip from '@/components/ledger/LedgerInfoTip'
import LedgerOverflowMenu from '@/components/ledger/LedgerOverflowMenu'
import useIsPhone from '@/hooks/useIsPhone'
import {
    PERIOD_OPTIONS,
    computeDateRange,
    type PeriodPreset,
} from '@/utils/periodRange'
import { PiArrowsClockwiseDuotone } from 'react-icons/pi'
import '@/features/jobs/sections/JobsHeaderSection/styles/index.css'

export default function JobsHeaderSection(props: JobsHeaderSectionProps) {
    const { t } = useTranslation()
    const dates = useJobsHeaderSection(props)
    const isPhone = useIsPhone()
    const periodLabel = (period: PeriodPreset) =>
        period === 'custom'
            ? t('ledger.period.custom')
            : t(`ledger.period.${period}`)
    const changePhonePeriod = (value: string) => {
        const period = value as PeriodPreset
        if (period === 'custom') {
            props.onPeriodChange(period, undefined, null)
            return
        }
        props.onPeriodChange(
            period,
            period === 'lastNMonths' ? props.lastNMonths : undefined,
            computeDateRange(period, props.lastNMonths),
        )
    }

    return (
        <section className="flex flex-col gap-4">
            {isPhone ? (
                <div className="flex min-h-10 items-center gap-1.5">
                    <h4 className="mb-0 min-w-0 flex-1 truncate">
                        {t('jobs.list.title')}
                    </h4>
                    <LedgerInfoTip content={t('jobs.list.subtitle')} />
                    <LedgerChipSelect
                        value={props.period}
                        title={t('ledger.components.period')}
                        chipLabel={periodLabel(props.period)}
                        options={PERIOD_OPTIONS.map((option) => ({
                            value: option.value,
                            label: periodLabel(option.value),
                            keepOpen:
                                option.value === 'custom' ||
                                option.value === 'lastNMonths',
                        }))}
                        onChange={changePhonePeriod}
                    >
                        {props.period === 'lastNMonths' && (
                            <div className="border-t border-gray-100 px-1 pt-3 dark:border-gray-800">
                                <Input
                                    type="number"
                                    min={1}
                                    step="1"
                                    value={props.lastNMonths ?? 2}
                                    onChange={(event) => {
                                        const months =
                                            parseInt(event.target.value, 10) ||
                                            1
                                        props.onPeriodChange(
                                            'lastNMonths',
                                            months,
                                            computeDateRange(
                                                'lastNMonths',
                                                months,
                                            ),
                                        )
                                    }}
                                />
                            </div>
                        )}
                        {props.period === 'custom' && (
                            <div className="flex flex-col gap-3 border-t border-gray-100 px-1 pt-3 dark:border-gray-800">
                                <label>
                                    {t('jobs.list.from')}
                                    <DatePicker
                                        placeholder={t(
                                            'jobs.list.fromPlaceholder',
                                        )}
                                        value={dates.from}
                                        onChange={dates.changeFrom}
                                    />
                                </label>
                                <label>
                                    {t('jobs.list.to')}
                                    <DatePicker
                                        placeholder={t(
                                            'jobs.list.toPlaceholder',
                                        )}
                                        value={dates.to}
                                        onChange={dates.changeTo}
                                    />
                                </label>
                            </div>
                        )}
                    </LedgerChipSelect>
                    <LedgerOverflowMenu
                        items={[
                            {
                                key: 'refresh',
                                label: t('jobs.list.refresh'),
                                icon: <PiArrowsClockwiseDuotone />,
                                loading: props.loading,
                                disabled: props.loading,
                                onClick: props.onRefresh,
                            },
                        ]}
                    />
                </div>
            ) : (
                <div className="flex flex-wrap items-center justify-between gap-4">
                    <div>
                        <h3>{t('jobs.list.title')}</h3>
                        <p className="text-sm text-gray-500">
                            {t('jobs.list.subtitle')}
                        </p>
                    </div>
                    <div className="flex flex-wrap gap-2">
                        <PeriodSelect
                            value={props.period}
                            lastNMonths={props.lastNMonths}
                            onChange={props.onPeriodChange}
                        />
                        <Button
                            loading={props.loading}
                            disabled={props.loading}
                            onClick={props.onRefresh}
                        >
                            {t('jobs.list.refresh')}
                        </Button>
                    </div>
                </div>
            )}
            {!isPhone && props.period === 'custom' && (
                <div className="flex flex-wrap gap-4">
                    <label>
                        {t('jobs.list.from')}
                        <DatePicker
                            placeholder={t('jobs.list.fromPlaceholder')}
                            value={dates.from}
                            onChange={dates.changeFrom}
                        />
                    </label>
                    <label>
                        {t('jobs.list.to')}
                        <DatePicker
                            placeholder={t('jobs.list.toPlaceholder')}
                            value={dates.to}
                            onChange={dates.changeTo}
                        />
                    </label>
                </div>
            )}
            {props.error && (
                <Alert showIcon type="danger">
                    {props.error}
                </Alert>
            )}
        </section>
    )
}
