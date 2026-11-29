import Spinner from '@/kit/ui/Spinner'
import type { SetupStepProps } from '../../interfaces'

/** Step 4: confirmation, then a loading screen with messages while the setup is completed. */
const FinishStep = ({ state }: SetupStepProps) =>
    state.isFinishing ? (
        <div className="flex flex-col items-center gap-4 py-10">
            <Spinner size={40} />
            <p className="text-sm font-medium">{state.finishMessage}</p>
        </div>
    ) : (
        <p className="text-sm text-gray-500 dark:text-gray-400">
            Your platform is ready. Finish to start using it. Everything you
            chose here can be changed later from the Platform page.
        </p>
    )

export default FinishStep
