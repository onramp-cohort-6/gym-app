import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { ContentFiltersProps } from '../../interfaces'

const ContentFilters = ({
    filters,
    typeOptions,
    statusOptions,
    onChange,
}: ContentFiltersProps) => {
    const { t } = useTranslation()

    return (
        <>
            <div className="w-44">
                <Select
                    size="sm"
                    isSearchable={false}
                    aria-label={t('gym.feedModeration.type')}
                    options={typeOptions}
                    value={typeOptions.find(
                        (option) => option.value === filters.type,
                    )}
                    onChange={(option) =>
                        onChange({ type: option?.value ?? '' })
                    }
                />
            </div>
            <div className="w-52">
                <Select
                    size="sm"
                    isSearchable={false}
                    aria-label={t('gym.feedModeration.status')}
                    options={statusOptions}
                    value={statusOptions.find(
                        (option) => option.value === filters.status,
                    )}
                    onChange={(option) =>
                        onChange({ status: option?.value ?? '' })
                    }
                />
            </div>
        </>
    )
}

export default ContentFilters
