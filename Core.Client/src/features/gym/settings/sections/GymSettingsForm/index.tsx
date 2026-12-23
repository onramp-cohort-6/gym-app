import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Switcher from '@/kit/ui/Switcher'
import { Form } from '@/kit/ui/Form'
import Field from './Field'
import type { GymSettingsFormProps } from '../../interfaces'

const GymSettingsForm = ({ form, isSaving, onSave }: GymSettingsFormProps) => {
    const { t } = useTranslation()

    return (
        <Form
            onSubmit={(e) => {
                e.preventDefault()
                onSave()
            }}
        >
            <div className="flex flex-col gap-4">
                <Card>
                    <h5 className="mb-4">{t('gym.settings.contactTitle')}</h5>
                    <Field
                        form={form}
                        name="address"
                        label={t('gym.settings.address')}
                    />
                    <Field
                        ltr
                        form={form}
                        name="phone"
                        inputMode="tel"
                        label={t('gym.settings.phone')}
                    />
                    <Field
                        textArea
                        form={form}
                        name="description"
                        label={t('gym.settings.description')}
                    />
                </Card>

                <Card>
                    <h5>{t('gym.settings.checkInTitle')}</h5>
                    <p className="mt-1 mb-4 text-sm text-gray-500 dark:text-gray-400">
                        {t('gym.settings.checkInHint')}
                    </p>
                    <div className="grid gap-x-4 sm:grid-cols-2">
                        <Field
                            ltr
                            form={form}
                            name="latitude"
                            label={t('gym.settings.latitude')}
                            hint={t('gym.settings.locationHint')}
                        />
                        <Field
                            ltr
                            form={form}
                            name="longitude"
                            label={t('gym.settings.longitude')}
                        />
                    </div>
                    <Field
                        ltr
                        form={form}
                        name="checkInRadiusMeters"
                        inputMode="numeric"
                        label={t('gym.settings.radius')}
                    />
                </Card>

                <Card>
                    <h5 className="mb-4">{t('gym.settings.rulesTitle')}</h5>
                    <div className="mb-6 flex items-start justify-between gap-4">
                        <div>
                            <p
                                id="joinRequiresApproval"
                                className="font-semibold"
                            >
                                {t('gym.settings.joinRequiresApproval')}
                            </p>
                            <p className="text-sm text-gray-500 dark:text-gray-400">
                                {t('gym.settings.joinRequiresApprovalHint')}
                            </p>
                        </div>
                        <Controller
                            name="joinRequiresApproval"
                            control={form.control}
                            render={({ field }) => (
                                <Switcher
                                    ref={field.ref}
                                    name={field.name}
                                    checked={field.value}
                                    aria-labelledby="joinRequiresApproval"
                                    onChange={(checked) =>
                                        field.onChange(checked)
                                    }
                                />
                            )}
                        />
                    </div>
                    <Field
                        ltr
                        form={form}
                        name="bookingCancelWindowHours"
                        inputMode="numeric"
                        label={t('gym.settings.cancelWindow')}
                    />
                    <div className="grid gap-x-4 sm:grid-cols-2">
                        <Field
                            ltr
                            form={form}
                            name="partnerRequestExpiryDays"
                            inputMode="numeric"
                            label={t('gym.settings.partnerExpiry')}
                        />
                        <Field
                            ltr
                            form={form}
                            name="declineWaitDays"
                            inputMode="numeric"
                            label={t('gym.settings.declineWait')}
                        />
                    </div>
                </Card>

                <div>
                    <Button
                        variant="solid"
                        type="submit"
                        loading={isSaving}
                        disabled={!form.formState.isDirty}
                    >
                        {t('gym.settings.save')}
                    </Button>
                </div>
            </div>
        </Form>
    )
}

export default GymSettingsForm
