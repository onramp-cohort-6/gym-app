import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import PasswordInput from '@/kit/shared/PasswordInput'
import type { AssistantsSectionProps, NewAssistantForm } from '../../interfaces'

const EMPTY: NewAssistantForm = {
    email: '',
    username: '',
    password: '',
    firstName: '',
    lastName: '',
}

/** Support users: create one, and replace the (organisation, role) pairs they may enter. */
const AssistantsSection = ({
    assistants,
    isAssistantsLoading,
    isAssistantsSaving,
    grantRoles,
    organisations,
    createAssistant,
    loadGrantRoles,
    saveAssistantGrants,
}: AssistantsSectionProps) => {
    const { t } = useTranslation()
    const [form, setForm] = useState<NewAssistantForm>(EMPTY)
    const [organisationId, setOrganisationId] = useState<string | null>(null)
    const [roleId, setRoleId] = useState<string | null>(null)

    const organisationOptions = organisations.map((o) => ({
        value: o.id,
        label: o.name,
    }))
    const roleOptions = grantRoles.map((r) => ({ value: r.id, label: r.name }))
    const canCreate = form.password && (form.email || form.username)

    const set = (key: keyof NewAssistantForm, value: string) =>
        setForm((f) => ({ ...f, [key]: value }))

    const handleCreate = async () => {
        if (await createAssistant(form)) setForm(EMPTY)
    }

    const pick = (id: string | null) => {
        setOrganisationId(id)
        setRoleId(null)
        void loadGrantRoles(id)
    }

    const addGrant = (
        userId: string,
        current: AssistantsSectionProps['assistants'][number]['grants'],
    ) => {
        if (!organisationId || !roleId) return
        const next = [
            ...current.map((g) => ({
                workspaceId: g.workspaceId,
                roleId: g.roleId,
            })),
            { workspaceId: organisationId, roleId },
        ]
        void saveAssistantGrants(userId, next)
    }

    const removeGrant = (
        userId: string,
        current: AssistantsSectionProps['assistants'][number]['grants'],
        index: number,
    ) =>
        void saveAssistantGrants(
            userId,
            current
                .filter((_, i) => i !== index)
                .map((g) => ({ workspaceId: g.workspaceId, roleId: g.roleId })),
        )

    return (
        <div>
            <div className="mb-6 grid max-w-xl gap-3">
                <Input
                    value={form.email}
                    placeholder={t('platform.assistants.email')}
                    onChange={(e) => set('email', e.target.value)}
                />
                <Input
                    value={form.username}
                    placeholder={t('platform.assistants.username')}
                    onChange={(e) => set('username', e.target.value)}
                />
                <Input
                    value={form.firstName}
                    placeholder={t('platform.assistants.firstName')}
                    onChange={(e) => set('firstName', e.target.value)}
                />
                <Input
                    value={form.lastName}
                    placeholder={t('platform.assistants.lastName')}
                    onChange={(e) => set('lastName', e.target.value)}
                />
                <PasswordInput
                    value={form.password}
                    autoComplete="new-password"
                    placeholder={t('platform.assistants.password')}
                    onChange={(e) => set('password', e.target.value)}
                />
                <div>
                    <Button
                        variant="solid"
                        loading={isAssistantsSaving}
                        disabled={!canCreate}
                        onClick={handleCreate}
                    >
                        {t('platform.assistants.create')}
                    </Button>
                </div>
            </div>

            {isAssistantsLoading && <p>{t('platform.assistants.loading')}</p>}
            {!isAssistantsLoading && assistants.length === 0 && (
                <p className="text-sm">{t('platform.assistants.empty')}</p>
            )}

            <div className="grid gap-4">
                {assistants.map((a) => (
                    <div
                        key={a.userId}
                        className="rounded-lg border border-gray-200 p-4 dark:border-gray-700"
                    >
                        <p className="font-semibold">
                            {[a.firstName, a.lastName]
                                .filter(Boolean)
                                .join(' ') ||
                                a.username ||
                                a.email}
                        </p>
                        <p className="mb-3 text-sm">
                            {a.email ?? a.username}
                            {!a.isActive &&
                                ` · ${t('platform.assistants.inactive')}`}
                        </p>
                        {a.grants.length === 0 && (
                            <p className="mb-2 text-sm">
                                {t('platform.assistants.noGrants')}
                            </p>
                        )}
                        <ul className="mb-3 grid gap-1">
                            {a.grants.map((g, i) => (
                                <li
                                    key={`${g.workspaceId}-${g.roleId}`}
                                    className="flex items-center justify-between gap-2 text-sm"
                                >
                                    <span>
                                        {g.workspaceName} · {g.roleName}
                                    </span>
                                    <Button
                                        size="xs"
                                        loading={isAssistantsSaving}
                                        onClick={() =>
                                            removeGrant(a.userId, a.grants, i)
                                        }
                                    >
                                        {t('platform.assistants.remove')}
                                    </Button>
                                </li>
                            ))}
                        </ul>
                        <div className="grid gap-2 sm:grid-cols-3">
                            <Select
                                isClearable
                                placeholder={t('platform.support.organisation')}
                                options={organisationOptions}
                                value={
                                    organisationOptions.find(
                                        (o) => o.value === organisationId,
                                    ) ?? null
                                }
                                onChange={(o) => pick(o?.value ?? null)}
                            />
                            <Select
                                isDisabled={!organisationId}
                                placeholder={t('platform.support.role')}
                                options={roleOptions}
                                value={
                                    roleOptions.find(
                                        (o) => o.value === roleId,
                                    ) ?? null
                                }
                                onChange={(o) => setRoleId(o?.value ?? null)}
                            />
                            <Button
                                disabled={!organisationId || !roleId}
                                loading={isAssistantsSaving}
                                onClick={() => addGrant(a.userId, a.grants)}
                            >
                                {t('platform.assistants.addGrant')}
                            </Button>
                        </div>
                    </div>
                ))}
            </div>
        </div>
    )
}

export default AssistantsSection
