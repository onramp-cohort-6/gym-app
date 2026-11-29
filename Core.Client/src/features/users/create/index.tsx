import Button from '@/kit/ui/Button'
import Container from '@/kit/shared/Container'
import Loading from '@/kit/shared/Loading'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import UserCreateForm from '@/features/users/form/UserCreateForm'
import MethodChoiceSection from './sections/MethodChoiceSection'
import InviteUserSection from './sections/InviteUserSection'
import useUserCreate from './hooks'
import { TbTrash, TbArrowNarrowLeft } from 'react-icons/tb'
import { useNavigate } from 'react-router'

const UserCreate = () => {
    const {
        method,
        setMethod,
        canChangeMethod,
        canInviteByEmail,
        isInviting,
        onInviteSubmit,
        roles,
        workspaces,
        loading,
        isSubmitting,
        passwordRuleErrors,
        usernameError,
        discardDialogOpen,
        setDiscardDialogOpen,
        onWorkspaceChange,
        onFormSubmit,
        onConfirmDiscard,
        onCancelDiscard,
    } = useUserCreate()

    const navigate = useNavigate()

    const title =
        method === 'invite'
            ? 'Invite a user'
            : method === 'choice'
              ? 'Add a user'
              : 'New User'

    return (
        <Loading loading={loading || method === null}>
            {/* Same page container and spacing as the other pages (Roles, Users list): Container, then a
                mb-4 title row, then cards with extra inner spacing. */}
            <Container className="pb-6">
                <div className="mb-4 flex items-center justify-between">
                    <h3>{title}</h3>
                    {canChangeMethod && method !== 'choice' && (
                        <Button
                            type="button"
                            variant="plain"
                            size="sm"
                            onClick={() => setMethod('choice')}
                        >
                            Change method
                        </Button>
                    )}
                </div>

                {method === 'choice' && (
                    <MethodChoiceSection
                        canInviteByEmail={canInviteByEmail}
                        onChoose={setMethod}
                    />
                )}

                {method === 'invite' && (
                    <InviteUserSection
                        workspaces={workspaces}
                        roles={roles}
                        canInviteByEmail={canInviteByEmail}
                        isInviting={isInviting}
                        onWorkspaceChange={onWorkspaceChange}
                        onSubmit={onInviteSubmit}
                    />
                )}

                {method === 'force' && (
                    <UserCreateForm
                        roles={roles}
                        workspaces={workspaces}
                        passwordRuleErrors={passwordRuleErrors}
                        usernameError={usernameError}
                        onWorkspaceChange={onWorkspaceChange}
                        onFormSubmit={onFormSubmit}
                    >
                        <Container>
                            <div className="flex items-center justify-between px-8">
                                <Button
                                    type="button"
                                    variant="plain"
                                    icon={<TbArrowNarrowLeft />}
                                    onClick={() => navigate(-1)}
                                >
                                    Back
                                </Button>
                                <div className="flex items-center gap-2">
                                    <Button
                                        type="button"
                                        customColorClass={() =>
                                            'border-error ring-1 ring-error text-error hover:border-error hover:ring-error hover:text-error bg-transparent'
                                        }
                                        icon={<TbTrash />}
                                        onClick={() =>
                                            setDiscardDialogOpen(true)
                                        }
                                    >
                                        Discard
                                    </Button>
                                    <Button
                                        variant="solid"
                                        type="submit"
                                        loading={isSubmitting}
                                    >
                                        Create
                                    </Button>
                                </div>
                            </div>
                        </Container>
                    </UserCreateForm>
                )}

                <ConfirmDialog
                    isOpen={discardDialogOpen}
                    type="danger"
                    title="Discard changes"
                    onClose={onCancelDiscard}
                    onRequestClose={onCancelDiscard}
                    onCancel={onCancelDiscard}
                    onConfirm={onConfirmDiscard}
                >
                    <p>
                        Are you sure you want to discard this? This action
                        can&apos;t be undone.
                    </p>
                </ConfirmDialog>
            </Container>
        </Loading>
    )
}

export default UserCreate
