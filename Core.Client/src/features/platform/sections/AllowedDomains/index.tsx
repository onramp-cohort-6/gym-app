import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import type { AllowedDomainsSectionProps } from '../../interfaces'

/** Allowed email domains of a Managed organisation; members outside them are flagged, never removed. */
const AllowedDomainsSection = ({
    organisations,
    flaggedMembers,
    isDomainsSaving,
    loadFlaggedMembers,
    saveAllowedDomains,
}: AllowedDomainsSectionProps) => {
    const { t } = useTranslation()
    const [organisationId, setOrganisationId] = useState<string | null>(null)
    const [domains, setDomains] = useState('')

    const options = organisations.map((o) => ({ value: o.id, label: o.name }))

    const pick = (id: string | null) => {
        setOrganisationId(id)
        void loadFlaggedMembers(id)
    }

    const save = () => {
        if (!organisationId) return
        const list = domains
            .split(/[\s,;]+/)
            .map((d) => d.trim())
            .filter(Boolean)
        void saveAllowedDomains(organisationId, list)
    }

    return (
        <div>
            <div className="grid max-w-xl gap-3">
                <Select
                    isClearable
                    placeholder={t('platform.support.organisation')}
                    options={options}
                    value={
                        options.find((o) => o.value === organisationId) ?? null
                    }
                    onChange={(o) => pick(o?.value ?? null)}
                />
                <Input
                    value={domains}
                    placeholder={t('platform.domains.placeholder')}
                    onChange={(e) => setDomains(e.target.value)}
                />
                <div>
                    <Button
                        variant="solid"
                        loading={isDomainsSaving}
                        disabled={!organisationId}
                        onClick={save}
                    >
                        {t('platform.domains.save')}
                    </Button>
                </div>
            </div>
            {organisationId && (
                <div className="mt-4">
                    <p className="mb-1 font-semibold">
                        {t('platform.domains.flagged')}
                    </p>
                    {flaggedMembers.length === 0 ? (
                        <p className="text-sm">
                            {t('platform.domains.noFlagged')}
                        </p>
                    ) : (
                        <ul className="grid gap-1 text-sm">
                            {flaggedMembers.map((m) => (
                                <li key={m.userId}>
                                    {m.email} ({m.domain})
                                </li>
                            ))}
                        </ul>
                    )}
                </div>
            )}
        </div>
    )
}

export default AllowedDomainsSection
