import { useTranslation } from 'react-i18next'
import Card from '@/kit/ui/Card'
import Container from '@/kit/shared/Container'
import Branding from '@/features/account/settings/sections/Workspaces/Branding'
import useGymSettings from './hooks'
import GymSettingsForm from './sections/GymSettingsForm'
import LoadMessage from './sections/LoadMessage'

/** Settings of the session gym (M1.8). Name, logo, time zone and currency are workspace settings and save on their own. */
const GymSettings = () => {
    const { t } = useTranslation()
    const state = useGymSettings()

    return (
        <Container className="max-w-3xl">
            <h3 className="mb-6">{t('gym.settings.title')}</h3>
            {state.status === 'ready' ? (
                <div className="flex flex-col gap-4">
                    <Card>
                        <Branding
                            open
                            isCurrent
                            requireTimeZone
                            workspaceId={state.workspaceId}
                            onChanged={() => undefined}
                        />
                    </Card>
                    <GymSettingsForm
                        form={state.form}
                        isSaving={state.isSaving}
                        onSave={state.save}
                    />
                </div>
            ) : (
                <LoadMessage status={state.status} onRetry={state.reload} />
            )}
        </Container>
    )
}

export default GymSettings
