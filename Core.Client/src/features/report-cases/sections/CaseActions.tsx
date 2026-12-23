import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import type { ModerationActionType } from '@/infrastructure/api/gym/reportApi'
import type { CaseActionsProps } from '../interfaces'

/** The note box and the six actions. The server has the final word on what applies. */
const CaseActions = ({ detail, reportCase }: CaseActionsProps) => {
    const { t } = useTranslation()
    const { note, runningAction, confirming } = detail
    const { contentStatus } = reportCase.content
    const isUndecided =
        reportCase.status === 'Open' || reportCase.status === 'InReview'

    const actions: { action: ModerationActionType; applies: boolean }[] = [
        { action: 'HideContent', applies: contentStatus === 'Visible' },
        { action: 'RestoreContent', applies: contentStatus === 'Hidden' },
        { action: 'RemoveContent', applies: contentStatus !== 'Deleted' },
        { action: 'WarnMember', applies: true },
        { action: 'Dismiss', applies: isUndecided },
        { action: 'Note', applies: note.trim() !== '' },
    ]

    return (
        <section>
            <label className="block mb-1 font-semibold" htmlFor="case-note">
                {t('reportCases.note')}
            </label>
            <Input
                textArea
                id="case-note"
                dir="auto"
                value={note}
                placeholder={t('reportCases.noteHint')}
                disabled={runningAction !== null}
                onChange={(event) => detail.setNote(event.target.value)}
            />
            <div className="mt-3 flex flex-wrap gap-2">
                {actions.map(({ action, applies }) => (
                    <Button
                        key={action}
                        size="sm"
                        type="button"
                        loading={runningAction === action}
                        disabled={!applies || runningAction !== null}
                        onClick={() => detail.choose(action)}
                    >
                        {t(`reportCases.actions.${action}`)}
                    </Button>
                ))}
            </div>

            <ConfirmDialog
                isOpen={confirming !== null}
                type="danger"
                title={confirming ? t(`reportCases.actions.${confirming}`) : ''}
                confirmText={t('reportCases.confirm')}
                cancelText={t('reportCases.cancel')}
                confirmButtonProps={{
                    loading: runningAction !== null,
                    disabled: runningAction !== null,
                }}
                cancelButtonProps={{ disabled: runningAction !== null }}
                closable={runningAction === null}
                onClose={runningAction ? undefined : detail.cancelConfirm}
                onCancel={detail.cancelConfirm}
                onConfirm={detail.confirm}
            >
                <p>
                    {confirming &&
                        t(`reportCases.confirmText.${confirming}`, {
                            name: reportCase.reportedUser.displayName,
                        })}
                </p>
            </ConfirmDialog>
        </section>
    )
}

export default CaseActions
