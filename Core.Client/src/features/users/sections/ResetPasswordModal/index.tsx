import { useState, useEffect } from 'react'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import { FormItem } from '@/kit/ui/Form'
import Input from '@/kit/ui/Input'
import type { ResetPasswordModalProps } from '../../interfaces'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

const ResetPasswordModal = ({
    open,
    user,
    onClose,
    onConfirm,
}: ResetPasswordModalProps) => {
    const [password, setPassword] = useState('')
    const [error, setError] = useState('')
    const [submitting, setSubmitting] = useState(false)

    useEffect(() => {
        if (open) {
            setPassword('')
            setError('')
        }
    }, [open])

    const handleConfirm = async () => {
        if (!password) {
            setError('Password is required')
            return
        }
        if (password.length < PASSWORD_MIN_LENGTH) {
            setError(
                `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
            )
            return
        }
        setSubmitting(true)
        try {
            await onConfirm(password)
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <Dialog isOpen={open} width={420} onClose={onClose}>
            <h5 className="mb-2 text-lg font-semibold">Reset Password</h5>
            <p className="text-gray-500 text-sm mb-4">
                Set a new password for{' '}
                <span className="font-medium text-gray-800">{user?.email}</span>
                .
            </p>

            <FormItem
                label="New Password"
                invalid={!!error}
                errorMessage={error}
            >
                <Input
                    type="password"
                    placeholder={`Min ${PASSWORD_MIN_LENGTH} chars, upper, lower, digit, special`}
                    value={password}
                    onChange={(e) => {
                        setPassword(e.target.value)
                        setError('')
                    }}
                />
            </FormItem>

            <div className="flex justify-end gap-2 mt-6">
                <Button
                    variant="default"
                    disabled={submitting}
                    onClick={onClose}
                >
                    Cancel
                </Button>
                <Button
                    variant="solid"
                    loading={submitting}
                    onClick={handleConfirm}
                >
                    Reset Password
                </Button>
            </div>
        </Dialog>
    )
}

export default ResetPasswordModal
