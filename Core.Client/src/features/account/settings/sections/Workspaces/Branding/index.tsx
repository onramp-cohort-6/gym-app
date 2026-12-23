import { useRef } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Spinner from '@/kit/ui/Spinner'
import { FormItem } from '@/kit/ui/Form'
import useBranding from './hooks'
import type { BrandingOption, BrandingProps } from './interfaces'

const pick = (options: BrandingOption[], value: string | null) =>
    options.find((o) => o.value === value) ?? null

/**
 * Phase 11 — branding of the workspace being managed: logo, display name, time zone and currency.
 * The endpoints act on the caller's session workspace, so for any other workspace the section only
 * asks the admin to switch to it first (no request is made).
 */
const Branding = (props: BrandingProps) => {
    const { t } = useTranslation()
    const state = useBranding(props)
    const fileInput = useRef<HTMLInputElement>(null)

    if (!props.isCurrent) {
        return (
            <div>
                <p className="font-medium mb-1">
                    {t('workspaceBranding.title')}
                </p>
                <p className="text-sm text-gray-500">
                    {t('workspaceBranding.switchFirst')}
                </p>
            </div>
        )
    }

    if (state.isLoading) {
        return (
            <div className="flex justify-center py-4">
                <Spinner size={22} />
            </div>
        )
    }

    return (
        <div className="flex flex-col gap-4">
            <p className="font-medium">{t('workspaceBranding.title')}</p>

            <div className="flex items-center gap-3">
                <div className="w-16 h-16 rounded-lg border border-gray-200 dark:border-gray-600 flex items-center justify-center overflow-hidden bg-gray-50 dark:bg-gray-700">
                    {state.logoUrl ? (
                        <img
                            src={state.logoUrl}
                            alt={t('workspaceBranding.logo')}
                            className="max-w-full max-h-full object-contain"
                        />
                    ) : (
                        <span className="text-xs text-gray-400">
                            {t('workspaceBranding.noLogo')}
                        </span>
                    )}
                </div>
                <div className="flex gap-2">
                    <input
                        ref={fileInput}
                        type="file"
                        accept="image/png,image/jpeg,image/webp,image/gif"
                        className="hidden"
                        onChange={(e) => {
                            const file = e.target.files?.[0]
                            e.target.value = ''
                            if (file) void state.onUploadLogo(file)
                        }}
                    />
                    <Button
                        size="sm"
                        loading={state.isLogoBusy}
                        onClick={() => fileInput.current?.click()}
                    >
                        {t('workspaceBranding.uploadLogo')}
                    </Button>
                    {state.logoUrl && (
                        <Button
                            size="sm"
                            variant="plain"
                            disabled={state.isLogoBusy}
                            onClick={() => void state.onRemoveLogo()}
                        >
                            {t('workspaceBranding.removeLogo')}
                        </Button>
                    )}
                </div>
            </div>

            <FormItem label={t('workspaceBranding.displayName')}>
                <Input
                    value={state.displayName}
                    maxLength={200}
                    placeholder={t('workspaceBranding.displayNameHint')}
                    onChange={(e) => state.onDisplayNameChange(e.target.value)}
                />
            </FormItem>

            <FormItem
                label={t('workspaceBranding.timeZone')}
                invalid={state.isTimeZoneMissing}
                errorMessage={t('workspaceBranding.timeZoneRequired')}
            >
                <Select
                    isClearable={!props.requireTimeZone}
                    options={state.timeZoneOptions}
                    value={pick(state.timeZoneOptions, state.timeZone)}
                    onChange={(opt) =>
                        state.onTimeZoneChange(
                            (opt as BrandingOption | null)?.value ?? null,
                        )
                    }
                />
            </FormItem>

            <FormItem label={t('workspaceBranding.currency')}>
                <Select
                    isClearable
                    options={state.currencyOptions}
                    value={pick(state.currencyOptions, state.currency)}
                    onChange={(opt) =>
                        state.onCurrencyChange(
                            (opt as BrandingOption | null)?.value ?? null,
                        )
                    }
                />
            </FormItem>

            <div>
                <Button
                    variant="solid"
                    loading={state.isSaving}
                    disabled={!state.isDirty || state.isTimeZoneMissing}
                    onClick={() => void state.onSave()}
                >
                    {t('workspaceBranding.save')}
                </Button>
            </div>
        </div>
    )
}

export default Branding
