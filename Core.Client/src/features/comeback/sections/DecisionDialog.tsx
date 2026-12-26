import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Input from '@/kit/ui/Input'
import type { CandidatesProps } from '../interfaces'

/** The "are you sure" step before cases are approved or rejected. */
const DecisionDialog = ({ candidates }: CandidatesProps) => {
    const { t } = useTranslation()
    const { decision, isSaving, selectedCount } = candidates
    const approving = decision === 'approve'
    const close = () => candidates.ask(null)

    return (
        <ConfirmDialog
            isOpen={decision !== null}
            type={approving ? 'info' : 'danger'}
            title={t(
                approving
                    ? 'comeback.cases.approveTitle'
                    : 'comeback.cases.rejectTitle',
            )}
            confirmText={t(
                approving ? 'comeback.cases.approve' : 'comeback.cases.reject',
            )}
            cancelText={t('comeback.cancel')}
            confirmButtonProps={{ loading: isSaving, disabled: isSaving }}
            cancelButtonProps={{ disabled: isSaving }}
            closable={!isSaving}
            onClose={close}
            onCancel={close}
            onConfirm={candidates.confirm}
        >
            {approving ? (
                <>
                    <p className="mb-3">
                        {t('comeback.cases.approveQuestion', {
                            selected: selectedCount,
                            percent: candidates.holdoutPercent,
                        })}
                    </p>
                    <Input
                        textArea
                        rows={3}
                        dir="auto"
                        aria-label={t('comeback.cases.message')}
                        placeholder={t('comeback.cases.message')}
                        value={candidates.message}
                        onChange={(e) => candidates.setMessage(e.target.value)}
                    />
                </>
            ) : (
                <p>
                    {t('comeback.cases.rejectQuestion', {
                        selected: selectedCount,
                    })}
                </p>
            )}
        </ConfirmDialog>
    )
}

export default DecisionDialog
