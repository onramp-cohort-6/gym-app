import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import CaseActions from './CaseActions'
import CaseStatusTag from './CaseStatusTag'
import type { ReportCaseDetailProps } from '../interfaces'

const ReportCaseDetail = ({ detail }: ReportCaseDetailProps) => {
    const { t, i18n } = useTranslation()
    const { reportCase, isLoading, hasFailed, retry } = detail

    if (hasFailed) {
        return (
            <Alert showIcon type="danger" title={t('reportCases.caseFailed')}>
                <Button size="sm" onClick={retry}>
                    {t('reportCases.retry')}
                </Button>
            </Alert>
        )
    }
    if (isLoading || !reportCase) {
        return (
            <div className="flex justify-center py-10">
                <Spinner size={32} />
            </div>
        )
    }

    const dates = new Intl.DateTimeFormat(i18n.language, {
        dateStyle: 'medium',
        timeStyle: 'short',
    })
    const when = (value: string) => dates.format(parseTimestamp(value))
    const { content, reports, actions } = reportCase
    const image = content.thumbnailUrl ?? content.mediaUrl

    return (
        <div className="flex flex-col gap-6">
            <div className="flex flex-wrap items-center gap-2">
                <span className="font-semibold">
                    {reportCase.reportedUser.displayName}
                </span>
                <Tag>{t(`reportCases.types.${reportCase.targetType}`)}</Tag>
                <CaseStatusTag status={reportCase.status} />
            </div>

            <section>
                <h6 className="mb-2">
                    {t('reportCases.content')}{' '}
                    <Tag>
                        {t(
                            `reportCases.contentStatuses.${content.contentStatus}`,
                        )}
                    </Tag>
                </h6>
                <p className="whitespace-pre-wrap break-words" dir="auto">
                    {content.text ?? t('reportCases.noText')}
                </p>
                {image && (
                    <img
                        className="mt-2 max-h-64 rounded-lg"
                        src={image}
                        alt={t('reportCases.mediaAlt')}
                    />
                )}
                {content.mediaUrl && (
                    <a
                        className="mt-1 block underline"
                        href={content.mediaUrl}
                        target="_blank"
                        rel="noreferrer"
                    >
                        {t('reportCases.openMedia')}
                    </a>
                )}
            </section>

            <CaseActions detail={detail} reportCase={reportCase} />

            <section>
                <h6 className="mb-2">{t('reportCases.reports')}</h6>
                <ul className="flex flex-col gap-3">
                    {reports.map((report) => (
                        <li
                            key={`${report.reporter.userId}-${report.createdAt}`}
                        >
                            <div className="font-medium">
                                {report.reporter.displayName} ·{' '}
                                {t(`reportCases.reasons.${report.reason}`)}
                            </div>
                            <div className="text-xs text-gray-500">
                                {when(report.createdAt)}
                            </div>
                            {report.details && (
                                <p dir="auto">{report.details}</p>
                            )}
                            {report.reportedTextCopy &&
                                report.reportedTextCopy !== content.text && (
                                    <p className="text-gray-500" dir="auto">
                                        {t('reportCases.textAtReport')}{' '}
                                        {report.reportedTextCopy}
                                    </p>
                                )}
                        </li>
                    ))}
                </ul>
            </section>

            <section>
                <h6 className="mb-2">{t('reportCases.log')}</h6>
                {actions.length === 0 ? (
                    <p className="text-gray-500">
                        {t('reportCases.noActions')}
                    </p>
                ) : (
                    <ul className="flex flex-col gap-3">
                        {actions.map((entry, index) => (
                            <li key={`${entry.createdAt}-${index}`}>
                                <div className="font-medium">
                                    {t(`reportCases.actions.${entry.action}`)} ·{' '}
                                    {entry.byName}
                                </div>
                                <div className="text-xs text-gray-500">
                                    {when(entry.createdAt)}
                                </div>
                                {entry.note && <p dir="auto">{entry.note}</p>}
                            </li>
                        ))}
                    </ul>
                )}
            </section>
        </div>
    )
}

export default ReportCaseDetail
