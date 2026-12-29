import { z } from 'zod'
import type { TFunction } from 'i18next'
import type {
    DayOfWeek,
    GymListingDto,
    UpdateGymListingRequest,
} from '@/infrastructure/api/gym/directoryApi'
import type {
    ListingFormValues,
    OpeningRange,
    RequiredListingField,
} from '../interfaces'

/** Sunday first, as the server orders them; the index is also dayjs's day number. */
export const WEEK: DayOfWeek[] = [
    'Sunday',
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
    'Saturday',
]

export const MAX_RANGES_PER_DAY = 3

const REQUIRED: RequiredListingField[] = [
    'city',
    'address',
    'latitude',
    'longitude',
]

/** What is still empty of the fields a listed gym needs. */
export const missingFields = (values: ListingFormValues) =>
    REQUIRED.filter((name) => !values[name].trim())

const byOpening = (a: OpeningRange, b: OpeningRange) =>
    a.opensAt.localeCompare(b.opensAt)

/** The server's rules (422 `Listing.InvalidHours`): ends after it starts, no overlap (touching is fine). */
function dayError(ranges: OpeningRange[]) {
    if (ranges.some((r) => !r.opensAt || !r.closesAt)) return 'bothTimes'
    if (ranges.some((r) => r.opensAt >= r.closesAt)) return 'order'
    const sorted = [...ranges].sort(byOpening)
    if (sorted.some((r, i) => i > 0 && r.opensAt < sorted[i - 1].closesAt))
        return 'overlap'
    return null
}

export function listingSchema(t: TFunction) {
    const coordinate = (max: number) =>
        z
            .string()
            .trim()
            .refine(
                (v) =>
                    v === '' ||
                    (/^-?\d+(\.\d+)?$/.test(v) && Math.abs(Number(v)) <= max),
                {
                    message: t('gym.listing.error.coordinate', {
                        min: -max,
                        max,
                    }),
                },
            )
    const text = (max: number) =>
        z.string().trim().max(max, t('gym.listing.error.tooLong', { max }))

    return z
        .object({
            isListed: z.boolean(),
            showPhone: z.boolean(),
            // The same limits as the server.
            description: text(2000),
            city: z.string(),
            area: text(100),
            address: text(500),
            latitude: coordinate(90),
            longitude: coordinate(180),
            days: z.array(
                z.array(
                    z.object({ opensAt: z.string(), closesAt: z.string() }),
                ),
            ),
            amenities: z.array(z.string()),
        })
        .superRefine((values, ctx) => {
            const fail = (path: (string | number)[], key: string) =>
                ctx.addIssue({ code: 'custom', path, message: t(key) })

            values.days.forEach((ranges, day) => {
                const error = dayError(ranges)
                if (error) fail(['days', day], `gym.listing.error.${error}`)
            })
            if (values.isListed) {
                missingFields(values).forEach((name) =>
                    fail([name], 'gym.listing.error.required'),
                )
            } else if (!values.latitude !== !values.longitude) {
                fail(
                    [values.latitude ? 'longitude' : 'latitude'],
                    'gym.listing.error.bothCoordinates',
                )
            }
        })
}

export function toFormValues(dto: GymListingDto): ListingFormValues {
    return {
        isListed: dto.isListed,
        showPhone: dto.showPhone,
        description: dto.description ?? '',
        city: dto.city ?? '',
        area: dto.area ?? '',
        address: dto.address ?? '',
        latitude: dto.latitude?.toString() ?? '',
        longitude: dto.longitude?.toString() ?? '',
        days: WEEK.map((day) =>
            dto.openingHours
                .filter((h) => h.dayOfWeek === day)
                .map(({ opensAt, closesAt }) => ({ opensAt, closesAt })),
        ),
        amenities: dto.amenities,
    }
}

/** Takes values the schema already accepted. */
export function toRequest(values: ListingFormValues): UpdateGymListingRequest {
    const textOrNull = (value: string) => value.trim() || null
    const numberOrNull = (value: string) =>
        value.trim() === '' ? null : Number(value)
    return {
        isListed: values.isListed,
        showPhone: values.showPhone,
        description: textOrNull(values.description),
        city: values.city || null,
        area: textOrNull(values.area),
        address: textOrNull(values.address),
        latitude: numberOrNull(values.latitude),
        longitude: numberOrNull(values.longitude),
        openingHours: values.days.flatMap((ranges, day) =>
            [...ranges]
                .sort(byOpening)
                .map((range) => ({ dayOfWeek: WEEK[day], ...range })),
        ),
        amenities: values.amenities,
    }
}
