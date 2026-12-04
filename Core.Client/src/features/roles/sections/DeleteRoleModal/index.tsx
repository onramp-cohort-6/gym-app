import { useState } from 'react'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import type { DeleteRoleModalProps } from '../../interfaces'

const DeleteRoleModal = ({
    open,
    role,
    onClose,
    onConfirm,
}: DeleteRoleModalProps) => {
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
        <Dialog isOpen={open} width={420} onClose={onClose}>
            <h5 className="mb-2 text-lg font-semibold text-red-600">
                Delete Role
            </h5>
            <p className="text-gray-600 mb-6">
                Are you sure you want to delete{' '}
                <span className="font-medium text-gray-900">{role?.name}</span>?
                This action cannot be undone.
            </p>
            <div className="flex justify-end gap-2">
                <Button
                    variant="default"
                    disabled={submitting}
                    onClick={onClose}
                >
                    Cancel
                </Button>
                <Button
                    variant="solid"
                    customColorClass={() =>
                        'bg-red-500 hover:bg-red-600 active:bg-red-700 text-white'
                    }
                    loading={submitting}
                    onClick={handleConfirm}
                >
                    Delete
                </Button>
            </div>
        </Dialog>
    )
}

export default DeleteRoleModal
