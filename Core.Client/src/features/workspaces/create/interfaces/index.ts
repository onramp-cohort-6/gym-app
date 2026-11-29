export interface CreateWorkspaceState {
    name: string
    setName: (name: string) => void
    isSubmitting: boolean
    createdWorkspace: { id: string; name: string } | null
    isSwitching: boolean
    handleSubmit: () => Promise<void>
    handleSwitchNow: () => Promise<void>
}
