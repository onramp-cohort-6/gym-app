import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import Alert from '@/kit/ui/Alert'
import Card from '@/kit/ui/Card'
import Tag from '@/kit/ui/Tag'
import { missingFields, toRequest, WEEK } from '../../hooks/schema'
import { optionName } from '../optionName'
import type { PreviewProps } from '../../interfaces'

/**
 * The public profile as it will be once saved: the fields of `DirectoryGymDto` and nothing else. It is built from
 * the request the form would send, and a field the public does not get (a hidden phone) is not drawn at all.
 */
const Preview = ({ form, options, info }: PreviewProps) => {
    const { t, i18n } = useTranslation()
    const values = form.watch()
    const profile = toRequest(values)
    const missing = missingFields(values)
    const nameOf = (list: typeof options.cities, code: string) => {
        const option = list.find((o) => o.code === code)
        return option ? optionName(option, i18n.language) : code
    }
    // The server answers in the order of the fixed list.
    const amenities = [
        ...options.amenities
            .map((a) => a.code)
            .filter((code) => values.amenities.includes(code)),
        ...values.amenities.filter(
            (code) => !options.amenities.some((a) => a.code === code),
        ),
    ]
    const hours = profile.openingHours ?? []
    const place = [profile.city && nameOf(options.cities, profile.city)]
        .concat(profile.area)
        .filter(Boolean)
        .join(' · ')
    const hasMap = profile.latitude !== null && profile.longitude !== null

    return (
        <section aria-labelledby="listing-preview">
            <h5 id="listing-preview">{t('gym.listing.previewTitle')}</h5>
            <p className="mb-3 text-sm text-gray-500 dark:text-gray-400">
                {t('gym.listing.previewHint')}
            </p>
            {(!values.isListed || missing.length > 0) && (
                <Alert showIcon className="mb-3" type="warning">
                    {values.isListed
                        ? t('gym.listing.previewMissing', {
                              fields: missing
                                  .map((name) => t(`gym.listing.${name}`))
                                  .join(t('gym.listing.listSeparator')),
                          })
                        : t('gym.listing.previewOff')}
                </Alert>
            )}
            <Card>
                <div className="flex flex-col gap-4 break-words">
                    <div className="flex items-center gap-3">
                        {info.logoUrl && (
                            <img
                                src={info.logoUrl}
                                alt=""
                                className="h-16 w-16 rounded-lg object-contain"
                            />
                        )}
                        <div className="min-w-0">
                            <h4>
                                <bdi>{info.name}</bdi>
                            </h4>
                            {place && <p>{place}</p>}
                        </div>
                    </div>

                    {profile.description && (
                        <p className="whitespace-pre-line">
                            <bdi>{profile.description}</bdi>
                        </p>
                    )}

                    {(profile.address || hasMap) && (
                        <div>
                            <h6 className="mb-1">{t('gym.listing.address')}</h6>
                            {profile.address && (
                                <p>
                                    <bdi>{profile.address}</bdi>
                                </p>
                            )}
                            {hasMap && (
                                <a
                                    className="text-primary"
                                    target="_blank"
                                    rel="noreferrer"
                                    href={`https://www.openstreetmap.org/?mlat=${profile.latitude}&mlon=${profile.longitude}#map=17/${profile.latitude}/${profile.longitude}`}
                                >
                                    {t('gym.listing.openMap')}
                                </a>
                            )}
                        </div>
                    )}

                    {profile.showPhone && info.phone && (
                        <div>
                            <h6 className="mb-1">{t('gym.listing.phone')}</h6>
                            <p>
                                <bdi dir="ltr">{info.phone}</bdi>
                            </p>
                        </div>
                    )}

                    {hours.length > 0 && (
                        <div>
                            <h6 className="mb-1">
                                {t('gym.listing.hoursTitle')}
                            </h6>
                            <dl className="grid grid-cols-[auto_1fr] gap-x-4">
                                {WEEK.map((day, index) => {
                                    const ranges = hours.filter(
                                        (h) => h.dayOfWeek === day,
                                    )
                                    return (
                                        <div key={day} className="contents">
                                            <dt>
                                                {dayjs()
                                                    .day(index)
                                                    .format('dddd')}
                                            </dt>
                                            <dd className="text-end">
                                                {ranges.length === 0
                                                    ? t('gym.listing.closed')
                                                    : ranges.map((r) => (
                                                          <span
                                                              key={r.opensAt}
                                                              className="ms-2 inline-block"
                                                          >
                                                              <bdi dir="ltr">
                                                                  {r.opensAt}–
                                                                  {r.closesAt}
                                                              </bdi>
                                                          </span>
                                                      ))}
                                            </dd>
                                        </div>
                                    )
                                })}
                            </dl>
                        </div>
                    )}

                    {amenities.length > 0 && (
                        <div>
                            <h6 className="mb-2">
                                {t('gym.listing.amenities')}
                            </h6>
                            <div className="flex flex-wrap gap-2">
                                {amenities.map((code) => (
                                    <Tag key={code}>
                                        {nameOf(options.amenities, code)}
                                    </Tag>
                                ))}
                            </div>
                        </div>
                    )}
                </div>
            </Card>
        </section>
    )
}

export default Preview
