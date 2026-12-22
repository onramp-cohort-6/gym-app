import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import type { ConfirmRemoveDialogProps } from './interfaces'

/** The "are you sure" step before a delete. Stays open (button loading) until the request finishes. */
const ConfirmRemoveDialog = ({
    isOpen,
    title,
    message,
    confirmText,
    cancelText,
    isRemoving,
    onConfirm,
    onCancel,
}: ConfirmRemoveDialogProps) => (
    <ConfirmDialog
        isOpen={isOpen}
        type="danger"
        title={title}
        confirmText={confirmText}
        cancelText={cancelText}
        confirmButtonProps={{ loading: isRemoving, disabled: isRemoving }}
        cancelButtonProps={{ disabled: isRemoving }}
        closable={!isRemoving}
        onClose={isRemoving ? undefined : onCancel}
        onCancel={onCancel}
        onConfirm={onConfirm}
    >
        <p>{message}</p>
    </ConfirmDialog>
)

export default ConfirmRemoveDialog
