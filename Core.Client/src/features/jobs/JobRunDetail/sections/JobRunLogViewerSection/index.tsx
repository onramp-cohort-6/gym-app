import { useTranslation } from 'react-i18next'
import { Button, Input, Select, Switcher, Tag } from '@/kit/ui'
import { JobLogLevel } from '@/infrastructure/api/jobApi'
import {
    formatLocalTime,
    jobLogLevel,
} from '@/features/jobs/hooks/jobPresentation'
import useJobRunLogViewerSection from '@/features/jobs/JobRunDetail/sections/JobRunLogViewerSection/hooks'
import type {
    JobRunLogViewerSectionProps,
    LogLevelOption,
} from '@/features/jobs/JobRunDetail/sections/JobRunLogViewerSection/interfaces'
import '@/features/jobs/JobRunDetail/sections/JobRunLogViewerSection/styles/index.css'

export default function JobRunLogViewerSection(
    props: JobRunLogViewerSectionProps,
) {
    const { t } = useTranslation()
    const view = useJobRunLogViewerSection(props)
    const selectedLevel =
        view.levelOptions.find(
            (option) =>
                option.value ===
                (view.minLevel === undefined ? '' : String(view.minLevel)),
        ) ?? view.levelOptions[0]

    return (
        <section className="flex flex-col gap-3">
            <div className="flex flex-wrap items-center gap-2">
                <div className="w-full sm:min-w-40 sm:w-auto">
                    <Select<LogLevelOption>
                        size="sm"
                        options={view.levelOptions}
                        value={selectedLevel}
                        onChange={(option) =>
                            view.setMinLevel(
                                option?.value
                                    ? (Number(option.value) as JobLogLevel)
                                    : undefined,
                            )
                        }
                    />
                </div>
                <Input
                    className="w-full flex-1 sm:min-w-48"
                    size="sm"
                    placeholder={t('jobs.logs.search')}
                    value={view.query}
                    onChange={(e) => view.setQuery(e.target.value)}
                />
                <Button size="sm" onClick={view.prevMatch}>
                    {t('jobs.logs.prev')}
                </Button>
                <Button size="sm" onClick={view.nextMatch}>
                    {t('jobs.logs.next')}
                </Button>
                <label className="flex items-center gap-2 text-sm">
                    <Switcher checked={view.follow} onChange={view.setFollow} />
                    {t('jobs.logs.follow')}
                </label>
                <span className="text-xs text-gray-500">
                    {t('jobs.logs.lineCount', {
                        count: view.visibleLogs.length,
                    })}
                </span>
                <Button size="sm" onClick={() => void view.copyAll()}>
                    {t('jobs.logs.copyAll')}
                </Button>
                <Button
                    size="sm"
                    loading={view.exporting}
                    onClick={() => void view.download()}
                >
                    {t('jobs.logs.download')}
                </Button>
            </div>
            {view.empty ? (
                <p className="text-sm text-gray-500 py-8 text-center">
                    {t('jobs.run.noLogs')}
                </p>
            ) : (
                <div
                    ref={view.parentRef}
                    className="job-log-viewer max-h-[60dvh] min-h-64 overflow-x-hidden overflow-y-auto rounded-lg border border-gray-200 bg-gray-50 text-xs dark:border-gray-700 dark:bg-gray-900 md:h-[28rem] md:max-h-none"
                    onScroll={view.onScroll}
                >
                    <div
                        className="relative w-full"
                        style={{
                            height: `${view.virtualizer.getTotalSize()}px`,
                        }}
                    >
                        {view.virtualizer.getVirtualItems().map((item) => {
                            const log = view.visibleLogs[item.index]
                            if (!log) return null
                            const level = jobLogLevel(log.level)
                            const open = Boolean(view.expanded[log.sequence])
                            const expandable = Boolean(
                                log.data !== null && log.data !== undefined
                                    ? true
                                    : log.exception,
                            )
                            return (
                                <div
                                    key={log.sequence}
                                    ref={view.virtualizer.measureElement}
                                    className="absolute start-0 end-0 px-3 py-1 text-xs leading-5"
                                    data-index={item.index}
                                    style={{
                                        transform: `translateY(${item.start}px)`,
                                    }}
                                >
                                    <div className="flex flex-wrap items-start gap-2">
                                        <span className="text-gray-500 shrink-0">
                                            {formatLocalTime(log.timestamp)}
                                        </span>
                                        <span className="text-gray-400 shrink-0">
                                            +{log.elapsedMs}ms
                                        </span>
                                        <Tag className={level.className}>
                                            {level.label}
                                        </Tag>
                                        {log.source ? (
                                            <span className="text-gray-500">
                                                [{log.source}]
                                            </span>
                                        ) : null}
                                        <span className="min-w-0 whitespace-pre-wrap break-words [overflow-wrap:anywhere]">
                                            {view
                                                .highlight(log.message)
                                                .map((part, index) =>
                                                    part.match ? (
                                                        <mark key={index}>
                                                            {part.text}
                                                        </mark>
                                                    ) : (
                                                        <span key={index}>
                                                            {part.text}
                                                        </span>
                                                    ),
                                                )}
                                        </span>
                                        {expandable && (
                                            <button
                                                type="button"
                                                className="text-primary hover:underline"
                                                onClick={() =>
                                                    view.toggleExpand(
                                                        log.sequence,
                                                    )
                                                }
                                            >
                                                {open
                                                    ? t('jobs.logs.collapse')
                                                    : t('jobs.logs.expand')}
                                            </button>
                                        )}
                                    </div>
                                    {open && (
                                        <div className="mt-1 ps-4 text-gray-600 dark:text-gray-300">
                                            {log.data !== null &&
                                                log.data !== undefined && (
                                                    <pre className="max-w-full whitespace-pre-wrap break-words [overflow-wrap:anywhere]">
                                                        {JSON.stringify(
                                                            log.data,
                                                            null,
                                                            2,
                                                        )}
                                                    </pre>
                                                )}
                                            {log.exception && (
                                                <pre className="max-w-full whitespace-pre-wrap break-words text-red-600 [overflow-wrap:anywhere]">
                                                    {log.exception}
                                                </pre>
                                            )}
                                        </div>
                                    )}
                                </div>
                            )
                        })}
                    </div>
                </div>
            )}
        </section>
    )
}
