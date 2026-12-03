import { useState, Component, type ReactNode } from 'react'
import { useNavigate } from 'react-router'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import Loading from '@/kit/shared/Loading'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import UserForm from '@/features/users/form/UserForm'
import useUserEdit from './hooks'
import { TbTrash, TbArrowNarrowLeft, TbLock } from 'react-icons/tb'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

class FormErrorBoundary extends Component<
    { children: ReactNode },
    { error: Error | null }
> {
    state = { error: null }
    static getDerivedStateFromError(error: Error) {
        return { error }
    }
    render() {
        if (this.state.error) {
            return (
                <div className="p-8 text-center text-red-500">
                    <p className="font-bold">Form error</p>
                    <p className="text-sm mt-1">
                        {(this.state.error as Error).message}
                    </p>
                </div>
            )
        }
        return this.props.children
    }
}

const UserEdit = () => {
    const {
        user,
        roles,
        memberships,
        loading,
        isSubmitting,
        usernameError,
        isChangingPassword,
        deleteDialogOpen,
        setDeleteDialogOpen,
        getDefaultValues,
        onWorkspaceChange,
        onFormSubmit,
        onConfirmDelete,
        onCancelDelete,
        onChangePassword,
    } = useUserEdit()

    const navigate = useNavigate()
    const [newPassword, setNewPassword] = useState('')
    const [confirmPassword, setConfirmPassword] = useState('')
    const [passwordError, setPasswordError] = useState('')

    const handleChangePassword = async () => {
        if (newPassword.length < PASSWORD_MIN_LENGTH) {
            setPasswordError(
                `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
            )
            return
        }
        if (newPassword !== confirmPassword) {
            setPasswordError('Passwords do not match')
            return
        }
        setPasswordError('')
        await onChangePassword(newPassword)
        setNewPassword('')
        setConfirmPassword('')
    }

    return (
        <Loading loading={loading}>
            {!loading && !user && (
                <div className="p-8 text-center text-gray-500">
                    User not found.
                </div>
            )}
            {!loading && user && (
                <>
                    <div className="px-4 pt-4">
                        <h3>Edit user</h3>
                    </div>
                    <FormErrorBoundary>
                        <UserForm
                            userId={user.id}
                            email={user.email}
                            roles={roles}
                            memberships={memberships}
                            usernameError={usernameError}
                            defaultValues={getDefaultValues()}
                            onWorkspaceChange={onWorkspaceChange}
                            onFormSubmit={onFormSubmit}
                            rightExtra={
                                <AdaptiveCard>
                                    <div className="flex items-center gap-2 mb-4">
                                        <TbLock className="text-lg text-gray-500" />
                                        <h5>Change Password</h5>
                                    </div>
                                    <div className="flex flex-col gap-4">
                                        <FormItem
                                            label="New Password"
                                            invalid={!!passwordError}
                                        >
                                            <Input
                                                type="password"
                                                placeholder={`Min ${PASSWORD_MIN_LENGTH} characters`}
                                                value={newPassword}
                                                onChange={(e) =>
                                                    setNewPassword(
                                                        e.target.value,
                                                    )
                                                }
                                            />
                                        </FormItem>
                                        <FormItem
                                            label="Confirm Password"
                                            invalid={!!passwordError}
                                            errorMessage={passwordError}
                                        >
                                            <Input
                                                type="password"
                                                placeholder="Repeat password"
                                                value={confirmPassword}
                                                onChange={(e) =>
                                                    setConfirmPassword(
                                                        e.target.value,
                                                    )
                                                }
                                            />
                                        </FormItem>
                                        <Button
                                            variant="solid"
                                            loading={isChangingPassword}
                                            onClick={handleChangePassword}
                                        >
                                            Update Password
                                        </Button>
                                    </div>
                                </AdaptiveCard>
                            }
                        >
                            <Container>
                                <div className="flex items-center justify-between px-8">
                                    <Button
                                        className="ltr:mr-3 rtl:ml-3"
                                        type="button"
                                        variant="plain"
                                        icon={<TbArrowNarrowLeft />}
                                        onClick={() => navigate(-1)}
                                    >
                                        Back
                                    </Button>
                                    <div className="flex items-center">
                                        <Button
                                            className="ltr:mr-3 rtl:ml-3"
                                            type="button"
                                            customColorClass={() =>
                                                'border-error ring-1 ring-error text-error hover:border-error hover:ring-error hover:text-error bg-transparent'
                                            }
                                            icon={<TbTrash />}
                                            onClick={() =>
                                                setDeleteDialogOpen(true)
                                            }
                                        >
                                            Delete
                                        </Button>
                                        <Button
                                            variant="solid"
                                            type="submit"
                                            loading={isSubmitting}
                                        >
                                            Save
                                        </Button>
                                    </div>
                                </div>
                            </Container>
                        </UserForm>
                    </FormErrorBoundary>
                    <ConfirmDialog
                        isOpen={deleteDialogOpen}
                        type="danger"
                        title="Delete user"
                        onClose={onCancelDelete}
                        onRequestClose={onCancelDelete}
                        onCancel={onCancelDelete}
                        onConfirm={onConfirmDelete}
                    >
                        <p>
                            Are you sure you want to delete this user? This
                            action can&apos;t be undone.
                        </p>
                    </ConfirmDialog>
                </>
            )}
        </Loading>
    )
}

export default UserEdit
