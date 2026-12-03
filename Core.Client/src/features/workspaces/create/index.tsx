import { Link } from 'react-router'
import useCreateWorkspaceState from './hooks'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { FormItem, Form } from '@/kit/ui/Form'
import { PiBuildingsDuotone, PiCheckCircleDuotone } from 'react-icons/pi'

/**
 * Self-service "start a second workspace" page (Phase 20) — reachable from the header's
 * WorkspaceSwitcher ("Create new workspace"). Two steps in one page rather than a wizard:
 * name it, then decide whether to switch into it now or keep working where you are.
 */
const CreateWorkspace = () => {
    const state = useCreateWorkspaceState()

    return (
        <Container className="max-w-lg">
            <AdaptiveCard>
                {state.createdWorkspace ? (
                    <div className="flex flex-col items-center text-center gap-4 py-6">
                        <PiCheckCircleDuotone className="text-5xl text-emerald-500" />
                        <div>
                            <h4 className="mb-1">
                                &ldquo;{state.createdWorkspace.name}&rdquo; is
                                ready
                            </h4>
                            <p className="text-sm text-gray-500">
                                You&apos;re its Admin. Switch into it now, or
                                keep working here and switch later from the
                                workspace menu in the header.
                            </p>
                        </div>
                        <div className="flex gap-2">
                            <Link to="/dashboard">
                                <Button variant="default">Maybe later</Button>
                            </Link>
                            <Button
                                variant="solid"
                                loading={state.isSwitching}
                                onClick={() => void state.handleSwitchNow()}
                            >
                                Switch to it now
                            </Button>
                        </div>
                    </div>
                ) : (
                    <>
                        <div className="flex items-center gap-3 mb-1">
                            <PiBuildingsDuotone className="text-2xl text-primary" />
                            <h4>Create a new workspace</h4>
                        </div>
                        <p className="text-sm text-gray-500 mb-6">
                            A workspace is its own space with its own members
                            and settings. You&apos;ll be its Admin.
                        </p>
                        <Form
                            onSubmit={(e) => {
                                e.preventDefault()
                                void state.handleSubmit()
                            }}
                        >
                            <FormItem label="Workspace name">
                                <Input
                                    autoFocus
                                    placeholder="e.g. Acme Marketing"
                                    value={state.name}
                                    onChange={(e) =>
                                        state.setName(e.target.value)
                                    }
                                />
                            </FormItem>
                            <div className="flex justify-end gap-2 mt-6">
                                <Link to="/dashboard">
                                    <Button type="button" variant="default">
                                        Cancel
                                    </Button>
                                </Link>
                                <Button
                                    variant="solid"
                                    type="submit"
                                    loading={state.isSubmitting}
                                    disabled={!state.name.trim()}
                                >
                                    Create workspace
                                </Button>
                            </div>
                        </Form>
                    </>
                )}
            </AdaptiveCard>
        </Container>
    )
}

export default CreateWorkspace
