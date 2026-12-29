import { useTranslation } from 'react-i18next'
import Card from '@/kit/ui/Card'
import Container from '@/kit/shared/Container'
import Branding from '@/features/account/settings/sections/Workspaces/Branding'
import useDirectoryListing from './hooks'
import ListingForm from './sections/ListingForm'
import LoadMessage from './sections/LoadMessage'
import Preview from './sections/Preview'

/** The session gym's entry in the public directory (M1.21-D): the switch, the profile and a preview. */
const DirectoryListing = () => {
    const { t } = useTranslation()
    const state = useDirectoryListing()

    return (
        <Container>
            <h3 className="mb-1">{t('gym.listing.title')}</h3>
            <p className="mb-6 text-gray-500 dark:text-gray-400">
                {t('gym.listing.intro')}
            </p>
            {state.status === 'ready' ? (
                <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]">
                    <div className="flex flex-col gap-4">
                        <Card>
                            <Branding
                                open
                                isCurrent
                                requireTimeZone
                                workspaceId={state.workspaceId}
                                onChanged={state.refreshInfo}
                            />
                        </Card>
                        <ListingForm
                            form={state.form}
                            options={state.options}
                            phone={state.info.phone}
                            isSaving={state.isSaving}
                            onSave={state.save}
                        />
                    </div>
                    <div className="xl:sticky xl:top-20">
                        <Preview
                            form={state.form}
                            options={state.options}
                            info={state.info}
                        />
                    </div>
                </div>
            ) : (
                <LoadMessage status={state.status} onRetry={state.reload} />
            )}
        </Container>
    )
}

export default DirectoryListing
