import { useTranslation } from 'react-i18next'
import { PiBuildingsDuotone } from 'react-icons/pi'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import type { NoAccessWorkspacesProps } from '../../interfaces'

const NoAccessWorkspaces = ({
    workspaces,
    notice,
    onOpen,
    onSignInAgain,
}: NoAccessWorkspacesProps) => {
    const { t } = useTranslation()

    return (
        <div className="text-center">
            <h2 className="mb-2">{t('noAccess.chooseTitle')}</h2>
            <p className="font-semibold heading-text mb-6">
                {t('noAccess.chooseBody')}
            </p>
            {notice && (
                <p className="mb-6 text-red-600" role="alert">
                    {t(`noAccess.${notice.kind}`, { gym: notice.gymName })}
                </p>
            )}
            <ul className="mb-6 flex flex-col gap-3 text-start">
                {workspaces.map((w) => (
                    <li
                        key={w.workspaceId}
                        className="flex items-center justify-between gap-3 rounded-lg border border-gray-200 dark:border-gray-600 p-3"
                    >
                        <div className="flex min-w-0 items-center gap-3">
                            {w.logoUrl ? (
                                <img
                                    src={w.logoUrl}
                                    alt=""
                                    className="h-8 w-8 rounded object-contain"
                                />
                            ) : (
                                <PiBuildingsDuotone className="text-3xl" />
                            )}
                            <div className="flex min-w-0 flex-col">
                                <span className="truncate font-semibold">
                                    {w.displayName || w.workspaceName}
                                </span>
                                <Tag className="w-fit text-xs">
                                    {w.roleName}
                                </Tag>
                            </div>
                        </div>
                        <Button
                            size="sm"
                            variant="solid"
                            onClick={() => onOpen(w.workspaceId)}
                        >
                            {t('noAccess.open')}
                        </Button>
                    </li>
                ))}
            </ul>
            <Button variant="plain" onClick={onSignInAgain}>
                {t('noAccess.signInAgain')}
            </Button>
        </div>
    )
}

export default NoAccessWorkspaces
