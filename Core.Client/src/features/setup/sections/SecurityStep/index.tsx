import InfoTip from '@/components/InfoTip'
import Switcher from '@/kit/ui/Switcher'
import { SECURITY_INFO } from '../../setupInfo'
import type { SetupStepProps } from '../../interfaces'

/** Step 2: email verification and multi-factor sign-in. Sign-up itself is a feature switch in step 1. */
const SecurityStep = ({ state }: SetupStepProps) => (
    <div className="flex flex-col gap-3">
        <p className="text-sm text-gray-500 dark:text-gray-400">
            Email verification needs a working email service, and each
            multi-factor channel needs its own service. Channels are managed on
            the Platform page.
        </p>
        <div className="flex items-center justify-between gap-3 rounded-lg border p-4">
            <div>
                <div className="flex items-center gap-1.5 font-semibold">
                    Verify email addresses
                    <InfoTip
                        {...SECURITY_INFO.requireEmailVerification}
                        label="About verifying email addresses"
                    />
                </div>
                <div className="text-sm text-gray-500 dark:text-gray-400">
                    New users confirm their email with a code.
                </div>
            </div>
            <Switcher
                checked={state.requireEmailVerification}
                disabled={state.isSettingsSaving}
                onChange={(_, e) =>
                    void state.setRequireEmailVerification(e.target.checked)
                }
            />
        </div>
        <div className="flex items-center justify-between gap-3 rounded-lg border p-4">
            <div>
                <div className="flex items-center gap-1.5 font-semibold">
                    Multi-factor sign-in
                    <InfoTip
                        {...SECURITY_INFO.mfaFeatureEnabled}
                        label="About multi-factor sign-in"
                    />
                </div>
                <div className="text-sm text-gray-500 dark:text-gray-400">
                    Let users add a second step when they sign in.
                </div>
            </div>
            <Switcher
                checked={state.mfaFeatureEnabled}
                disabled={state.isSettingsSaving}
                onChange={(_, e) =>
                    void state.setMfaFeatureEnabled(e.target.checked)
                }
            />
        </div>
    </div>
)

export default SecurityStep
