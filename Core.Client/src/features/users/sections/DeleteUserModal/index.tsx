import { useState } from 'react'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import type { DeleteUserModalProps } from '../../interfaces'

const DeleteUserModal = ({
    open,
    user,
    isSuperAdmin,
    onClose,
    onConfirm,
}: DeleteUserModalProps) => {
    const [submitting, setSubmitting] = useState(false)

    const handleConfirm = async () => {
        setSubmitting(true)
        try {
            await onConfirm()
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <Dialog isOpen={open} onClose={onClose} width={420}>
            <h5 className="mb-2 text-lg font-semibold text-red-600">
                Delete User
            </h5>
            <p className="text-gray-600 mb-6">
                Are you sure you want to delete{' '}
                <span className="font-medium text-gray-900">{user?.email}</span>
                ?{!isSuperAdmin && ' This action cannot be undone.'}
            </p>
            <div className="flex justify-end gap-2">
                <Button
                    variant="default"
                    onClick={onClose}
                    disabled={submitting}
                >
                    Cancel
                </Button>
                <Button
                    variant="solid"
                    customColorClass={() =>
                        'bg-red-500 hover:bg-red-600 active:bg-red-700 text-white'
                    }
                    onClick={handleConfirm}
                    loading={submitting}
                >
                    Delete
                </Button>
            </div>
        </Dialog>
    )
}

export default DeleteUserModal
