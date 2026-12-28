import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { Link } from 'react-router-dom'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Checkbox from '@/kit/ui/Checkbox'
import Select from '@/kit/ui/Select'
import Switcher from '@/kit/ui/Switcher'
import { Form, FormItem } from '@/kit/ui/Form'
import Field from './Field'
import HoursEditor from './HoursEditor'
import { optionName } from '../optionName'
import type { ListingFormProps, OptionChoice } from '../../interfaces'

const ListingForm = ({
    form,
    options,
    phone,
    isSaving,
    onSave,
}: ListingFormProps) => {
    const { t, i18n } = useTranslation()
    const cities: OptionChoice[] = options.cities.map((city) => ({
        ...city,
        value: city.code,
        label: optionName(city, i18n.language),
    }))
    // A saved code that left the list stays visible, so it can be unticked.
    const saved = form.watch('amenities')
    const amenities = [
        ...options.amenities.map((a) => ({
            code: a.code,
            label: optionName(a, i18n.language),
        })),
        ...saved
            .filter((code) => !options.amenities.some((a) => a.code === code))
            .map((code) => ({ code, label: code })),
    ]
    const cityError = form.formState.errors.city?.message

    const toggle = (name: 'isListed' | 'showPhone', hint: string) => (
        <div className="flex items-start justify-between gap-4">
            <div>
                <p id={name} className="font-semibold">
                    {t(`gym.listing.${name}`)}
                </p>
                <p className="text-sm text-gray-500 dark:text-gray-400">
                    {hint}
                </p>
            </div>
            <Controller
                name={name}
                control={form.control}
                render={({ field }) => (
                    <Switcher
                        ref={field.ref}
                        name={field.name}
                        checked={field.value}
                        aria-labelledby={name}
                        onChange={(checked) => field.onChange(checked)}
                    />
                )}
            />
        </div>
    )

    return (
        <Form
            onSubmit={(e) => {
                e.preventDefault()
                onSave()
            }}
        >
            <div className="flex flex-col gap-4">
                <Card>{toggle('isListed', t('gym.listing.isListedHint'))}</Card>

                <Card>
                    <h5 className="mb-4">{t('gym.listing.profileTitle')}</h5>
                    <Field
                        textArea
                        form={form}
                        name="description"
                        label={t('gym.listing.description')}
                    />
                    {toggle(
                        'showPhone',
                        phone
                            ? t('gym.listing.showPhoneHint')
                            : t('gym.listing.noPhone'),
                    )}
                    <p className="mt-2 text-sm">
                        {phone && (
                            <span className="me-2 font-semibold">
                                <bdi dir="ltr">{phone}</bdi>
                            </span>
                        )}
                        <Link className="text-primary" to="/gym/settings">
                            {t('gym.listing.changePhone')}
                        </Link>
                    </p>
                </Card>

                <Card>
                    <h5 className="mb-4">{t('gym.listing.locationTitle')}</h5>
                    <div className="grid gap-x-4 sm:grid-cols-2">
                        <FormItem
                            label={t('gym.listing.city')}
                            invalid={!!cityError}
                            errorMessage={cityError}
                        >
                            <Controller
                                name="city"
                                control={form.control}
                                render={({ field }) => (
                                    <Select
                                        isClearable
                                        placeholder={t(
                                            'gym.listing.cityPlaceholder',
                                        )}
                                        options={cities}
                                        value={
                                            cities.find(
                                                (c) => c.value === field.value,
                                            ) ?? null
                                        }
                                        onChange={(choice) =>
                                            field.onChange(
                                                (choice as OptionChoice | null)
                                                    ?.value ?? '',
                                            )
                                        }
                                    />
                                )}
                            />
                        </FormItem>
                        <Field
                            form={form}
                            name="area"
                            label={t('gym.listing.area')}
                        />
                    </div>
                    <Field
                        form={form}
                        name="address"
                        label={t('gym.listing.address')}
                    />
                    <div className="grid gap-x-4 sm:grid-cols-2">
                        <Field
                            ltr
                            form={form}
                            name="latitude"
                            label={t('gym.listing.latitude')}
                            hint={t('gym.listing.locationHint')}
                        />
                        <Field
                            ltr
                            form={form}
                            name="longitude"
                            label={t('gym.listing.longitude')}
                        />
                    </div>
                </Card>

                <Card>
                    <h5>{t('gym.listing.hoursTitle')}</h5>
                    <p className="mt-1 mb-4 text-sm text-gray-500 dark:text-gray-400">
                        {t('gym.listing.hoursHint')}
                    </p>
                    <HoursEditor form={form} />
                </Card>

                <Card>
                    <h5 className="mb-4">{t('gym.listing.amenities')}</h5>
                    <Controller
                        name="amenities"
                        control={form.control}
                        render={({ field }) => (
                            <div className="grid gap-3 sm:grid-cols-2">
                                {amenities.map(({ code, label }) => (
                                    <Checkbox
                                        key={code}
                                        checked={field.value.includes(code)}
                                        onChange={(checked) =>
                                            field.onChange(
                                                checked
                                                    ? [...field.value, code]
                                                    : field.value.filter(
                                                          (c) => c !== code,
                                                      ),
                                            )
                                        }
                                    >
                                        {label}
                                    </Checkbox>
                                ))}
                            </div>
                        )}
                    />
                </Card>

                <div>
                    <Button
                        variant="solid"
                        type="submit"
                        loading={isSaving}
                        disabled={!form.formState.isDirty}
                    >
                        {t('gym.listing.save')}
                    </Button>
                </div>
            </div>
        </Form>
    )
}

export default ListingForm
