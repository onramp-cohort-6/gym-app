import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { MemberFiltersProps } from '../../interfaces'

const MemberFilters = ({
    filters,
    statusOptions,
    roleOptions,
    onChange,
}: MemberFiltersProps) => {
    const { t } = useTranslation()

    return (
        <>
            <div className="w-44">
                <Select
                    size="sm"
                    isSearchable={false}
                    aria-label={t('gym.members.statusFilter')}
                    options={statusOptions}
                    value={statusOptions.find(
                        (option) => option.value === filters.status,
                    )}
                    onChange={(option) =>
                        option && onChange({ status: option.value })
                    }
                />
            </div>
            <div className="w-44">
                <Select
                    size="sm"
                    isSearchable={false}
                    aria-label={t('gym.members.roleFilter')}
                    options={roleOptions}
                    value={roleOptions.find(
                        (option) => option.value === filters.role,
                    )}
                    onChange={(option) =>
                        onChange({ role: option?.value ?? '' })
                    }
                />
            </div>
        </>
    )
}

export default MemberFilters
