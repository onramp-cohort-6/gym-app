import Select from '@/kit/ui/Select'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { AnalyticHeaderProps } from '../../interfaces'
import type { Period } from '@/domain/interfaces/IAnalyticDashboard'

const periodOptions: { value: Period; label: string }[] = [
    { value: 'thisMonth', label: 'Monthly' },
    { value: 'thisWeek', label: 'Weekly' },
    { value: 'thisYear', label: 'Annually' },
]

const AnalyticHeader = ({
    selectedPeriod,
    onSelectedPeriodChange,
}: AnalyticHeaderProps) => {
    return (
        <div className="flex flex-col md:flex-row md:items-center justify-between mb-2 gap-4">
            <div>
                <div className="flex items-center gap-2 mb-1">
                    <h4 className="mb-0">Analytic overview</h4>
                    {!isFeatureAvailable('dashboardAnalytics') && (
                        <ComingSoonBadge
                            feature="dashboardAnalytics"
                            label="Demo data"
                        />
                    )}
                </div>
                <p>Explore the metrics to understand trends and drive.</p>
            </div>
            <div className="flex items-center gap-2">
                <span>Show by:</span>
                <Select
                    className="w-[150px]"
                    size="sm"
                    placeholder="Select period"
                    value={
                        periodOptions.find((o) => o.value === selectedPeriod) ??
                        null
                    }
                    options={periodOptions}
                    isSearchable={false}
                    onChange={(option) => {
                        if (option?.value) {
                            onSelectedPeriodChange(option.value)
                        }
                    }}
                    classNames={{
                        control: (state) =>
                            [
                                'select-control',
                                '!bg-white dark:!bg-gray-800 !border-gray-200 dark:!border-gray-700',
                                state.isDisabled
                                    ? 'opacity-50 cursor-not-allowed'
                                    : '',
                                state.isFocused
                                    ? 'ring-1 ring-primary !border-primary'
                                    : '',
                            ]
                                .filter(Boolean)
                                .join(' '),
                    }}
                />
            </div>
        </div>
    )
}

export default AnalyticHeader
