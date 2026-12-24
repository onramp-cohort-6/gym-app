import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import Button from '@/kit/ui/Button'
import useFeedModeration from './hooks'
import ContentFilters from './sections/ContentFilters'
import HideDialog from './sections/HideDialog'

/** Staff moderation of the social feed (M7.9): hide or restore posts, reels, stories and comments. */
const FeedModeration = () => {
    const { t } = useTranslation()
    const {
        state,
        columns,
        typeOptions,
        statusOptions,
        hideDialog,
        askHide,
        restoringId,
        restore,
    } = useFeedModeration()

    return (
        <>
            <ListPage
                title={t('gym.feedModeration.title')}
                state={state}
                columns={columns}
                searchable={false}
                filtersSlot={
                    <ContentFilters
                        filters={state.filters}
                        typeOptions={typeOptions}
                        statusOptions={statusOptions}
                        onChange={state.setFilters}
                    />
                }
                rowActions={(item) => (
                    <>
                        {item.status === 'Published' && (
                            <Button size="xs" onClick={() => askHide(item)}>
                                {t('gym.feedModeration.hide')}
                            </Button>
                        )}
                        {item.status === 'Hidden' && (
                            <Button
                                size="xs"
                                loading={restoringId === item.id}
                                disabled={restoringId !== null}
                                onClick={() => void restore(item)}
                            >
                                {t('gym.feedModeration.restore')}
                            </Button>
                        )}
                    </>
                )}
                renderForm={() => null}
            />
            <HideDialog {...hideDialog} />
        </>
    )
}

export default FeedModeration
