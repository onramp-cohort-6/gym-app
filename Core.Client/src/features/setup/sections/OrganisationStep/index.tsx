import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import type { SetupStepProps } from '../../interfaces'

/** Step 3: the first organisation. You become its admin; more admins can be added later from Workspaces. */
const OrganisationStep = ({ state }: SetupStepProps) => (
    <div className="flex flex-col gap-3">
        <p className="text-sm text-gray-500 dark:text-gray-400">
            Create your first organisation, or skip this and add organisations
            later from the Workspaces page.
        </p>
        <div className="flex gap-2">
            <Input
                placeholder="Organisation name"
                value={state.organisationName}
                onChange={(e) => state.setOrganisationName(e.target.value)}
            />
            <Button
                variant="solid"
                loading={state.isOrganisationSaving}
                disabled={!state.organisationName.trim()}
                onClick={() => void state.createOrganisation()}
            >
                Create
            </Button>
        </div>
        {state.createdOrganisation && (
            <p className="text-sm text-emerald-600 dark:text-emerald-400">
                {state.createdOrganisation} was created.
            </p>
        )}
    </div>
)

export default OrganisationStep
