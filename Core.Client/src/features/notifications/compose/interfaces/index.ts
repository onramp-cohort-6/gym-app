import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { IUser } from '@/domain/interfaces/IUser'
import type { SendNotificationInput } from '@/domain/interfaces/INotification'

export interface NotificationsComposeState {
    isSubmitting: boolean
    workspaces: IWorkspace[]
    users: IUser[]
    /** Delivery channels (beyond in-app) whose service is active, per `GET /me/policy`. */
    deliveryChannels: ComposeDeliveryChannels

    handleSubmit: (data: SendNotificationInput) => Promise<void>
}

export interface ComposeDeliveryChannels {
    email: boolean
    sms: boolean
    whatsApp: boolean
}

export interface ComposeFormProps {
    isSubmitting: boolean
    workspaces: IWorkspace[]
    users: IUser[]
    deliveryChannels: ComposeDeliveryChannels
    onSubmit: (data: SendNotificationInput) => void
}
