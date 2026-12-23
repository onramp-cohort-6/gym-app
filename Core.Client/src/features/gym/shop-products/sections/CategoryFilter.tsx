import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { CategoryFilterProps } from '../interfaces'

const CategoryFilter = ({
    value,
    categories,
    onChange,
}: CategoryFilterProps) => {
    const { t } = useTranslation()
    const options = [
        { value: '', label: t('gym.shop.allCategories') },
        ...categories.map((c) => ({ value: c.id, label: c.name })),
    ]

    return (
        <Select
            className="min-w-48"
            size="sm"
            options={options}
            value={options.find((o) => o.value === value)}
            onChange={(option) => onChange(option?.value ?? '')}
        />
    )
}

export default CategoryFilter
