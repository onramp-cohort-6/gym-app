import InfoTip from '@/components/InfoTip'
import Container from '@/kit/shared/Container'
import { SETUP_PAGE_INFO } from './setupInfo'
import Card from '@/kit/ui/Card'
import Button from '@/kit/ui/Button'
import classNames from '@/kit/utils/classNames'
import useSetupState from './hooks'
import FeaturesStep from './sections/FeaturesStep'
import SecurityStep from './sections/SecurityStep'
import OrganisationStep from './sections/OrganisationStep'
import FinishStep from './sections/FinishStep'

const TITLES = {
    features: 'Features',
    security: 'Sign-in security',
    organisation: 'First organisation',
    finish: 'Finish',
} as const

/** First-run setup wizard (platform admin only): features, security, first organisation, finish. */
const Setup = () => {
    const state = useSetupState()

    return (
        <Container>
            <div className="mb-6">
                <h3 className="flex items-center gap-2">
                    Set up your platform
                    <InfoTip
                        {...SETUP_PAGE_INFO}
                        label="About the setup page"
                        placement="right"
                    />
                </h3>
                <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">
                    A few quick steps before you start. Every choice can be
                    changed later.
                </p>
            </div>
            <ol className="mb-4 flex flex-wrap gap-2">
                {state.steps.map((step, index) => (
                    <li
                        key={step}
                        className={classNames(
                            'rounded-full px-3 py-1 text-xs font-semibold',
                            index === state.stepIndex
                                ? 'bg-primary text-white'
                                : 'bg-gray-100 text-gray-600 dark:bg-gray-700 dark:text-gray-300',
                        )}
                    >
                        {index + 1}. {TITLES[step]}
                    </li>
                ))}
            </ol>
            <Card>
                {state.step === 'features' && <FeaturesStep />}
                {state.step === 'security' && <SecurityStep state={state} />}
                {state.step === 'organisation' && (
                    <OrganisationStep state={state} />
                )}
                {state.step === 'finish' && <FinishStep state={state} />}
                {!state.isFinishing && (
                    <div className="mt-6 flex justify-between">
                        <Button disabled={state.isFirst} onClick={state.back}>
                            Back
                        </Button>
                        {state.isLast ? (
                            <Button
                                variant="solid"
                                onClick={() => void state.finish()}
                            >
                                Finish setup
                            </Button>
                        ) : (
                            <Button variant="solid" onClick={state.next}>
                                {state.step === 'organisation' &&
                                !state.createdOrganisation
                                    ? 'Skip'
                                    : 'Next'}
                            </Button>
                        )}
                    </div>
                )}
            </Card>
        </Container>
    )
}

export default Setup
