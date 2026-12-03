import { useForm, Controller } from 'react-hook-form'
import Button from '@/kit/ui/Button'
import Switcher from '@/kit/ui/Switcher'
import Checkbox from '@/kit/ui/Checkbox'
import Radio from '@/kit/ui/Radio'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { NotificationSectionProps } from '../../interfaces'
import type { NotificationSettings } from '@/domain/interfaces/IAccountSettings'

const NotificationSection = ({
    settings,
    isSubmitting,
    onSubmit,
    emailNotificationsAvailable,
}: NotificationSectionProps) => {
    const { control, handleSubmit } = useForm<NotificationSettings>({
        values: settings ?? undefined,
    })

    return (
        <AdaptiveCard>
            <h5 className="mb-6">Notification</h5>
            <form onSubmit={handleSubmit(onSubmit)}>
                <div className="flex flex-col gap-6">
                    <div className="flex items-center justify-between">
                        <span className="font-medium">
                            Desktop notifications
                        </span>
                        <Controller
                            name="desktop"
                            control={control}
                            render={({ field }) => (
                                <Switcher
                                    checked={field.value}
                                    onChange={(checked) =>
                                        field.onChange(checked)
                                    }
                                />
                            )}
                        />
                    </div>
                    <div className="flex items-center justify-between">
                        <span className="font-medium">
                            Unread message badge
                        </span>
                        <Controller
                            name="unreadMessageBadge"
                            control={control}
                            render={({ field }) => (
                                <Switcher
                                    checked={field.value}
                                    onChange={(checked) =>
                                        field.onChange(checked)
                                    }
                                />
                            )}
                        />
                    </div>
                    {emailNotificationsAvailable && (
                        <div>
                            <p className="font-medium mb-2">
                                Email notifications
                            </p>
                            <Controller
                                name="email"
                                control={control}
                                render={({ field }) => (
                                    <Checkbox.Group
                                        value={field.value}
                                        onChange={field.onChange}
                                    >
                                        <div className="flex flex-col gap-2">
                                            <Checkbox value="newsAndUpdate">
                                                News and updates
                                            </Checkbox>
                                            <Checkbox value="tipsAndTutorial">
                                                Tips and tutorials
                                            </Checkbox>
                                        </div>
                                    </Checkbox.Group>
                                )}
                            />
                        </div>
                    )}
                    <div>
                        <p className="font-medium mb-2">Notify me about</p>
                        <Controller
                            name="notifymeAbout"
                            control={control}
                            render={({ field }) => (
                                <Radio.Group
                                    value={field.value}
                                    onChange={field.onChange}
                                >
                                    <div className="flex flex-col gap-2">
                                        <Radio value="allActivity">
                                            All activity
                                        </Radio>
                                        <Radio value="mentionsOnly">
                                            Mentions only
                                        </Radio>
                                        <Radio value="noMentions">
                                            No mentions
                                        </Radio>
                                    </div>
                                </Radio.Group>
                            )}
                        />
                    </div>
                </div>
                <div className="flex justify-end mt-6">
                    <Button
                        type="submit"
                        variant="solid"
                        loading={isSubmitting}
                    >
                        Save
                    </Button>
                </div>
            </form>
        </AdaptiveCard>
    )
}

export default NotificationSection
