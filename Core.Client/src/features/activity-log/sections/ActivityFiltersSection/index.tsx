import { useEffect, useState } from 'react'
import dayjs from 'dayjs'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import DatePicker from '@/kit/ui/DatePicker'
import type {
    ActivityLogFilters,
    ActivityFiltersSectionProps,
} from '../../interfaces'

const ActivityFiltersSection = ({
    filtersOpen,
    filters,
    onApply,
    onClear,
    onToggle,
}: ActivityFiltersSectionProps) => {
    const [localFilters, setLocalFilters] =
        useState<ActivityLogFilters>(filters)

    useEffect(() => {
        setLocalFilters(filters)
    }, [filters])

    if (!filtersOpen) {
        return (
            <div className="mb-4 flex items-center justify-end">
                <Button onClick={onToggle}>Filters</Button>
            </div>
        )
    }

    return (
        <div className="mb-4 border border-gray-200 dark:border-gray-700 rounded-lg p-4">
            <div className="flex items-center justify-between mb-4">
                <h5 className="mb-0">Filters</h5>
                <Button size="sm" onClick={onToggle}>
                    Close
                </Button>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-5 gap-4">
                <Input
                    value={localFilters.userId}
                    placeholder="Actor Email"
                    onChange={(e) =>
                        setLocalFilters((prev) => ({
                            ...prev,
                            userId: e.target.value,
                        }))
                    }
                />
                <Input
                    value={localFilters.entityType}
                    placeholder="Entity Type"
                    onChange={(e) =>
                        setLocalFilters((prev) => ({
                            ...prev,
                            entityType: e.target.value,
                        }))
                    }
                />
                <Input
                    value={localFilters.action}
                    placeholder="Action"
                    onChange={(e) =>
                        setLocalFilters((prev) => ({
                            ...prev,
                            action: e.target.value,
                        }))
                    }
                />

                <DatePicker
                    value={
                        localFilters.from
                            ? dayjs(localFilters.from).toDate()
                            : null
                    }
                    placeholder="From"
                    onChange={(value) =>
                        setLocalFilters((prev) => ({
                            ...prev,
                            from: value ? value.toISOString() : '',
                        }))
                    }
                />
                <DatePicker
                    value={
                        localFilters.to ? dayjs(localFilters.to).toDate() : null
                    }
                    placeholder="To"
                    onChange={(value) =>
                        setLocalFilters((prev) => ({
                            ...prev,
                            to: value ? value.toISOString() : '',
                        }))
                    }
                />
            </div>

            <div className="flex justify-end gap-2 mt-4">
                <Button
                    onClick={() => {
                        setLocalFilters({
                            userId: '',
                            workspaceId: '',
                            entityType: '',
                            action: '',
                            from: '',
                            to: '',
                        })
                        onClear()
                    }}
                >
                    Clear
                </Button>
                <Button variant="solid" onClick={() => onApply(localFilters)}>
                    Apply
                </Button>
            </div>
        </div>
    )
}

export default ActivityFiltersSection
