import { useTranslation } from 'react-i18next'
import { Alert, Button, Switcher } from '@/kit/ui'
import type { JobDetailHeaderSectionProps } from '@/features/jobs/JobDetail/sections/JobDetailHeaderSection/interfaces'
import LedgerInfoTip from '@/components/ledger/LedgerInfoTip'
import LedgerOverflowMenu from '@/components/ledger/LedgerOverflowMenu'
import useIsPhone from '@/hooks/useIsPhone'
import {
    PiArrowLeftBold,
    PiCalendarDuotone,
    PiPowerDuotone,
} from 'react-icons/pi'
import '@/features/jobs/JobDetail/sections/JobDetailHeaderSection/styles/index.css'

export default function JobDetailHeaderSection(
    props: JobDetailHeaderSectionProps,
) {
    const { t } = useTranslation()
    const isPhone = useIsPhone()
    return (
        <section className="flex flex-col gap-4">
            {!isPhone && (
                <button
                    type="button"
                    className="inline-flex w-fit items-center gap-1 text-start text-sm text-primary hover:underline"
                    onClick={props.onBack}
                >
                    <PiArrowLeftBold className="rtl:rotate-180" />
                    {t('jobs.detail.back')}
                </button>
            )}
            {props.forbidden && (
                <Alert showIcon type="danger">
                    {t('jobs.detail.forbidden')}
                </Alert>
            )}
            {props.notFound && (
                <Alert showIcon type="warning">
                    {t('jobs.detail.notFound')}
                </Alert>
            )}
            {props.error && !props.forbidden && !props.notFound && (
                <Alert showIcon type="danger">
                    {props.error}
                </Alert>
            )}
            {props.job &&
                (isPhone ? (
                    <>
                        <div className="flex min-h-10 items-center gap-1.5">
                            <button
                                type="button"
                                aria-label={t('jobs.detail.back')}
                                className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-primary"
                                onClick={props.onBack}
                            >
                                <PiArrowLeftBold className="rtl:rotate-180" />
                            </button>
                            <h4 className="mb-0 min-w-0 flex-1 truncate">
                                {props.job.name}
                            </h4>
                            <LedgerInfoTip
                                content={
                                    <>
                                        <p>{t('jobs.detail.subtitle')}</p>
                                        <p>{props.job.description}</p>
                                    </>
                                }
                            />
                            <LedgerOverflowMenu
                                items={[
                                    {
                                        key: 'toggle',
                                        label: props.job.isEnabled
                                            ? t('jobs.list.disabled')
                                            : t('jobs.list.enabled'),
                                        icon: <PiPowerDuotone />,
                                        checked: props.job.isEnabled,
                                        loading: props.toggling,
                                        disabled:
                                            props.toggling || props.loading,
                                        onClick: () =>
                                            props.onToggleEnabled(
                                                !props.job?.isEnabled,
                                            ),
                                    },
                                    {
                                        key: 'schedule',
                                        label: t('jobs.schedule.edit'),
                                        icon: <PiCalendarDuotone />,
                                        onClick: props.onEditSchedule,
                                    },
                                ]}
                            />
                        </div>
                        <p className="truncate px-1 text-xs text-gray-400">
                            {props.job.key}
                        </p>
                        <div className="fixed inset-x-3 bottom-[max(0.75rem,env(safe-area-inset-bottom))] z-30 rounded-xl bg-white/95 p-2 shadow-lg backdrop-blur dark:bg-gray-900/95 md:hidden">
                            <Button
                                block
                                variant="solid"
                                loading={props.triggering}
                                disabled={props.triggering || props.loading}
                                onClick={props.onTrigger}
                            >
                                {t('jobs.detail.runNow')}
                            </Button>
                        </div>
                    </>
                ) : (
                    <div className="flex flex-wrap items-start justify-between gap-4">
                        <div>
                            <h3>{props.job.name}</h3>
                            <p className="text-sm text-gray-500 mt-1">
                                {t('jobs.detail.subtitle')}
                            </p>
                            <p className="text-sm text-gray-500">
                                {props.job.description}
                            </p>
                            <p className="text-xs text-gray-400 mt-1">
                                {props.job.key}
                            </p>
                        </div>
                        <div className="flex flex-wrap items-center gap-4">
                            <label className="flex items-center gap-2">
                                <span className="text-sm">
                                    {t('jobs.detail.enabled')}
                                </span>
                                <Switcher
                                    checked={props.job.isEnabled}
                                    isLoading={props.toggling}
                                    disabled={props.toggling || props.loading}
                                    onChange={props.onToggleEnabled}
                                />
                            </label>
                            <Button
                                variant="solid"
                                loading={props.triggering}
                                disabled={props.triggering || props.loading}
                                onClick={props.onTrigger}
                            >
                                {t('jobs.detail.runNow')}
                            </Button>
                        </div>
                    </div>
                ))}
        </section>
    )
}
