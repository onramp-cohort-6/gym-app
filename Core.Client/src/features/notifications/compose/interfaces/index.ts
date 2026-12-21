import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { IUser } from '@/domain/interfaces/IUser'
import type { SendNotificationInput } from '@/domain/interfaces/INotification'

export interface NotificationsComposeState {
    isSubmitting: boolean
    workspaces: IWorkspace[]
    users: IUser[]
    /** True for gym staff: targeting is limited to the session gym. */
    isGymScoped: boolean
    /** The session gym (workspace) id; the target of "everyone in my gym". */
    gymWorkspaceId: string | null
    /** Active members of the session gym, for the member picker. */
    gymMembers: ComposeRecipientOption[]
    /** Delivery channels (beyond in-app) whose service is active, per `GET /me/policy`. */
    deliveryChannels: ComposeDeliveryChannels

    handleSubmit: (data: SendNotificationInput) => Promise<void>
}

export interface ComposeRecipientOption {
    value: string
    label: string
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
    isGymScoped: boolean
    gymWorkspaceId: string | null
    gymMembers: ComposeRecipientOption[]
    deliveryChannels: ComposeDeliveryChannels
    onSubmit: (data: SendNotificationInput) => void
}
