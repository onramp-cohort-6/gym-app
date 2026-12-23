import { z } from 'zod'
import type { TFunction } from 'i18next'
import type {
    GymSettingsDto,
    UpdateGymSettingsRequest,
} from '@/infrastructure/api/gym/gymAdminApi'
import type { GymSettingsFormValues } from '../interfaces'

/** The server's limits (`docs/gym/api-contract.md`, 422 `GymSettings.RadiusOutOfRange`). */
const RADIUS = { min: 25, max: 1000 }
/** The contract sets no upper limit for these; 999 only stops typing mistakes. */
const HOURS_OR_DAYS = { min: 0, max: 999 }
const EXPIRY_DAYS = { min: 1, max: 999 }

type Range = { min: number; max: number }

const inRange = (value: number, { min, max }: Range) =>
    value >= min && value <= max

export function gymSettingsSchema(t: TFunction) {
    const wholeNumber = (range: Range) =>
        z
            .string()
            .trim()
            .refine((v) => /^\d+$/.test(v) && inRange(Number(v), range), {
                message: t('gym.settings.error.wholeNumber', range),
            })
    const coordinate = (range: Range) =>
        z
            .string()
            .trim()
            .refine(
                (v) =>
                    v === '' ||
                    (/^-?\d+(\.\d+)?$/.test(v) && inRange(Number(v), range)),
                { message: t('gym.settings.error.coordinate', range) },
            )

    return z
        .object({
            // Lengths of the GymSettings columns.
            address: z.string().trim().max(500),
            phone: z.string().trim().max(50),
            description: z.string().trim().max(2000),
            latitude: coordinate({ min: -90, max: 90 }),
            longitude: coordinate({ min: -180, max: 180 }),
            checkInRadiusMeters: wholeNumber(RADIUS),
            bookingCancelWindowHours: wholeNumber(HOURS_OR_DAYS),
            partnerRequestExpiryDays: wholeNumber(EXPIRY_DAYS),
            declineWaitDays: wholeNumber(HOURS_OR_DAYS),
            joinRequiresApproval: z.boolean(),
        })
        .superRefine((values, ctx) => {
            if ((values.latitude === '') === (values.longitude === '')) return
            ctx.addIssue({
                code: 'custom',
                path: [values.latitude === '' ? 'latitude' : 'longitude'],
                message: t('gym.settings.error.bothCoordinates'),
            })
        })
}

export function toFormValues(dto: GymSettingsDto): GymSettingsFormValues {
    return {
        address: dto.address ?? '',
        phone: dto.phone ?? '',
        description: dto.description ?? '',
        latitude: dto.latitude?.toString() ?? '',
        longitude: dto.longitude?.toString() ?? '',
        checkInRadiusMeters: String(dto.checkInRadiusMeters),
        bookingCancelWindowHours: String(dto.bookingCancelWindowHours),
        partnerRequestExpiryDays: String(dto.partnerRequestExpiryDays),
        declineWaitDays: String(dto.declineWaitDays),
        joinRequiresApproval: dto.joinRequiresApproval,
    }
}

/** Takes values the schema already accepted (trimmed and in range). */
export function toRequest(
    values: GymSettingsFormValues,
): UpdateGymSettingsRequest {
    const numberOrNull = (value: string) =>
        value === '' ? null : Number(value)
    return {
        address: values.address || null,
        phone: values.phone || null,
        description: values.description || null,
        latitude: numberOrNull(values.latitude),
        longitude: numberOrNull(values.longitude),
        checkInRadiusMeters: Number(values.checkInRadiusMeters),
        bookingCancelWindowHours: Number(values.bookingCancelWindowHours),
        partnerRequestExpiryDays: Number(values.partnerRequestExpiryDays),
        declineWaitDays: Number(values.declineWaitDays),
        joinRequiresApproval: values.joinRequiresApproval,
    }
}
