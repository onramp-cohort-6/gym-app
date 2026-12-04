import { useEffect, useState } from 'react'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import { FormItem } from '@/kit/ui/Form'
import Input from '@/kit/ui/Input'
import type {
    WorkspaceFormModalProps,
    WorkspaceFormValues,
} from '../../interfaces'

const WorkspaceFormModal = ({
    open,
    onClose,
    onSubmit,
}: WorkspaceFormModalProps) => {
    const [form, setForm] = useState<WorkspaceFormValues>({ name: '' })
    const [nameError, setNameError] = useState('')
    const [submitting, setSubmitting] = useState(false)

    useEffect(() => {
        if (open) {
            setForm({ name: '' })
            setNameError('')
        }
    }, [open])

    const handleSubmit = async () => {
        if (!form.name.trim()) {
            setNameError('Name is required')
            return
        }
        setSubmitting(true)
        try {
            await onSubmit(form)
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <Dialog isOpen={open} width={440} onClose={onClose}>
            <h5 className="mb-1 text-lg font-semibold">Add Workspace</h5>

            <div className="flex flex-col gap-4 mt-4">
                <FormItem
                    label="Workspace Name"
                    invalid={!!nameError}
                    errorMessage={nameError}
                >
                    <Input
                        placeholder="e.g. Acme Corp"
                        value={form.name}
                        onChange={(e) => {
                            setForm((f) => ({ ...f, name: e.target.value }))
                            setNameError('')
                        }}
                    />
                </FormItem>
            </div>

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
                    onClick={handleSubmit}
                >
                    Create
                </Button>
            </div>
        </Dialog>
    )
}

export default WorkspaceFormModal
