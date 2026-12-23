import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import type { LeaveChoiceCardProps } from '../../interfaces'

const LeaveChoiceCard = ({ memberName, choice }: LeaveChoiceCardProps) => {
    const { t } = useTranslation()
    const hiding = choice.pending === 'hide'

    return (
        <Card>
            <h5 className="mb-2">{t('gym.memberDetails.leaveChoice.title')}</h5>
            <p>{t('gym.memberDetails.leaveChoice.description')}</p>
            {choice.contentHidden !== null && (
                <p role="status" className="mt-2 font-semibold">
                    {t(
                        choice.contentHidden
                            ? 'gym.memberDetails.leaveChoice.nowHidden'
                            : 'gym.memberDetails.leaveChoice.nowKept',
                    )}
                </p>
            )}
            <div className="mt-4 flex flex-wrap gap-2">
                <Button size="sm" onClick={() => choice.ask('hide')}>
                    {t('gym.memberDetails.leaveChoice.hide')}
                </Button>
                <Button size="sm" onClick={() => choice.ask('keep')}>
                    {t('gym.memberDetails.leaveChoice.keep')}
                </Button>
            </div>
            <ConfirmDialog
                isOpen={choice.isConfirmOpen}
                type={hiding ? 'warning' : 'info'}
                title={t(
                    hiding
                        ? 'gym.memberDetails.leaveChoice.hideTitle'
                        : 'gym.memberDetails.leaveChoice.keepTitle',
                )}
                confirmText={t(
                    hiding
                        ? 'gym.memberDetails.leaveChoice.hide'
                        : 'gym.memberDetails.leaveChoice.keep',
                )}
                cancelText={t('gym.memberDetails.leaveChoice.cancel')}
                confirmButtonProps={{
                    loading: choice.isSaving,
                    disabled: choice.isSaving,
                }}
                cancelButtonProps={{ disabled: choice.isSaving }}
                onClose={choice.cancel}
                onCancel={choice.cancel}
                onConfirm={choice.confirm}
            >
                <p>
                    {t(
                        hiding
                            ? 'gym.memberDetails.leaveChoice.hideMessage'
                            : 'gym.memberDetails.leaveChoice.keepMessage',
                        { member: memberName },
                    )}
                </p>
            </ConfirmDialog>
        </Card>
    )
}

export default LeaveChoiceCard
