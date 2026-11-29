import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Select from '@/kit/ui/Select'
import PasswordInput from '@/kit/shared/PasswordInput'
import type { SupportSessionSectionProps } from '../../interfaces'

/**
 * Enter an organisation as a chosen role (platform admin: any; support user: the granted pairs the
 * backend will accept). The session is short, audited and cannot change account security.
 */
const SupportSessionSection = ({
    organisations,
    roles,
    organisationId,
    roleId,
    isStarting,
    onSelectOrganisation,
    onSelectRole,
    onStart,
}: SupportSessionSectionProps) => {
    const { t } = useTranslation()
    const [password, setPassword] = useState('')

    const organisationOptions = organisations.map((o) => ({
        value: o.id,
        label: o.name,
    }))
    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))

    return (
        <div>
            <Alert className="mb-4" type="info">
                {t('platform.support.notice')}
            </Alert>
            <div className="grid max-w-xl gap-3">
                <div>
                    <label className="mb-1 block text-sm font-semibold">
                        {t('platform.support.organisation')}
                    </label>
                    <Select
                        isClearable
                        options={organisationOptions}
                        value={
                            organisationOptions.find(
                                (o) => o.value === organisationId,
                            ) ?? null
                        }
                        onChange={(option) =>
                            onSelectOrganisation(option?.value ?? null)
                        }
                    />
                </div>
                <div>
                    <label className="mb-1 block text-sm font-semibold">
                        {t('platform.support.role')}
                    </label>
                    <Select
                        isDisabled={!organisationId}
                        options={roleOptions}
                        value={
                            roleOptions.find((o) => o.value === roleId) ?? null
                        }
                        onChange={(option) =>
                            onSelectRole(option?.value ?? null)
                        }
                    />
                </div>
                <div>
                    <label className="mb-1 block text-sm font-semibold">
                        {t('platform.support.password')}
                    </label>
                    <PasswordInput
                        value={password}
                        autoComplete="current-password"
                        onChange={(e) => setPassword(e.target.value)}
                    />
                </div>
                <div>
                    <Button
                        variant="solid"
                        loading={isStarting}
                        disabled={!organisationId || !roleId || !password}
                        onClick={() => onStart(password)}
                    >
                        {t('platform.support.start')}
                    </Button>
                </div>
            </div>
        </div>
    )
}

export default SupportSessionSection
