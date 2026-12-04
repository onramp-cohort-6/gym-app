import type { InfoContent } from '@/components/InfoTip/interfaces'

/** Explains the whole setup page (the "i" next to its title). */
export const SETUP_PAGE_INFO: InfoContent = {
    description:
        'This wizard runs once, for the platform admin. It decides which features your platform offers, how people sign in, and creates your first organisation. Nothing here is permanent.',
    example:
        'Turn off Billing now, and you can turn it back on later from the Platform page.',
}

/** The two switches of the "Sign-in security" step. */
export const SECURITY_INFO = {
    requireEmailVerification: {
        description:
            'New users must confirm their email address with a 6-digit code before they can use the app. It only takes effect once an email service is configured.',
        example:
            'Sara signs up with sara@acme.com and receives a code by email; she enters it to unlock her account.',
    },
    mfaFeatureEnabled: {
        description:
            'Lets users add a second step when they sign in, such as a code from an authenticator app. Turning it off hides it for everyone.',
        example:
            'After typing her password, Sara also enters the 6-digit code from her authenticator app.',
    },
} satisfies Record<string, InfoContent>

/** One entry per feature switch, keyed by the backend feature key (FeatureRegistry.Keys). */
export const FEATURE_INFO: Record<string, InfoContent> = {
    signUp: {
        description:
            'Lets anyone create an account from the sign-in page. Off means only invited or admin-created users can join.',
        example: 'A visitor clicks "Sign up" and creates their own account.',
    },
    inviteByEmail: {
        description:
            'Admins can invite people to an organisation by email; the invitee follows a link to join.',
        example: 'Invite omar@acme.com to the Sales organisation.',
    },
    socialLogin: {
        description:
            'Sign in with a Google account instead of a password. It needs a Google client id to be configured on the server.',
        example: 'Click "Continue with Google".',
    },
    passwordReset: {
        description:
            'Shows "Forgot password" on the sign-in page and resets the password with an emailed code. Needs an email service.',
        example:
            'A user who forgot their password gets a code by email and sets a new one.',
    },
    phoneLogin: {
        description:
            'Lets people type a confirmed phone number (with its country code) instead of an email or username on the sign-in page. The password is still required. Off means phone numbers are no longer accepted there.',
        example: 'Sign in with +961 3 123 456 and the usual password.',
    },
    'mfa.totp': {
        description:
            'Two-step sign-in using an authenticator app on the phone. Works without any provider.',
        example:
            'Google Authenticator shows a new 6-digit code every 30 seconds.',
    },
    'mfa.email': {
        description:
            'Two-step sign-in where the code is sent by email. Needs an email service.',
        example: 'A code arrives in the inbox after the password step.',
    },
    'mfa.sms': {
        description:
            'Two-step sign-in where the code is sent by text message. Needs an SMS provider (Twilio).',
        example: "A code arrives as an SMS on the user's phone.",
    },
    'mfa.whatsapp': {
        description:
            'Two-step sign-in where the code is sent on WhatsApp. Needs the Twilio provider.',
        example: 'A code arrives as a WhatsApp message.',
    },
    'mfa.push': {
        description:
            "Two-step sign-in approved from a push notification on the user's device. Needs a push provider (Firebase).",
        example: 'Tap "Approve" on the phone to finish signing in.',
    },
    sessions: {
        description:
            'Lets users see the devices they are signed in on and sign out of any of them.',
        example: 'Sign out the old laptop from the Security settings.',
    },
    accountDataExport: {
        description: 'Lets users download a copy of their own account data.',
        example: 'A user clicks "Export my data" in account settings.',
    },
    accountDeletion: {
        description: 'Lets users deactivate their own account.',
        example: 'A user who left the company deactivates their account.',
    },
    emailVerification: {
        description:
            'Shows the email-verification screens and lets users confirm their address. Pair it with "Verify email addresses" in the Sign-in security step.',
        example: 'The "Enter your code" page after sign-up.',
    },
    'notifications.inbox': {
        description: 'The in-app notification inbox with real-time updates.',
        example: 'A bell icon shows 3 unread notifications.',
    },
    'notifications.compose': {
        description: 'Lets admins write and send notifications to users.',
        example: 'An admin sends "Maintenance tonight at 22:00" to everyone.',
    },
    'notifications.sent': {
        description: 'Lets admins review the notifications they already sent.',
        example: "Check who received last week's announcement.",
    },
    'notifications.channel.email': {
        description:
            'Allows sending a notification by email as well as in-app. Needs an email service.',
        example: 'The maintenance notice is also emailed.',
    },
    'notifications.channel.sms': {
        description:
            'Allows sending a notification by SMS. Needs an SMS provider (Twilio).',
        example: 'An urgent alert is also texted.',
    },
    'notifications.channel.whatsapp': {
        description:
            'Allows sending a notification on WhatsApp. Needs the Twilio provider.',
        example: 'A reminder is sent on WhatsApp.',
    },
    'notifications.channel.push': {
        description:
            'Allows sending a push notification to devices. Needs a push provider (Firebase).',
        example: 'A push alert pops up on the phone.',
    },
    workspaceCreation: {
        description:
            'Lets ordinary users create their own organisation. Off means only platform admins can.',
        example: 'A new user creates "Omar\'s Team" without asking an admin.',
    },
    workspaceSwitcher: {
        description:
            'Shows the menu for switching between the organisations a user belongs to.',
        example: 'Switch from "Sales" to "Support" in the top bar.',
    },
    workspaceDomains: {
        description:
            'Lets an organisation accept new members only from approved email domains.',
        example: 'Only @acme.com addresses can join Acme.',
    },
    workspacePasswordPolicy: {
        description:
            'Lets a managed organisation force its members to change their password.',
        example:
            'After a security incident, everyone in Acme must set a new password.',
    },
    users: {
        description: 'The Users page: list, view, edit and deactivate users.',
        example: 'Find Sara and deactivate her account.',
    },
    usersForceAdd: {
        description:
            'Lets authorised admins create a user directly with a password instead of inviting them by email.',
        example: 'Create an account for a colleague who has no email yet.',
    },
    roles: {
        description:
            'The Roles page: create roles and choose what each can do.',
        example: 'Create a "Support agent" role.',
    },
    permissions: {
        description:
            'The Permissions page: see every permission and who holds it.',
        example: 'Check who can manage users.',
    },
    platformPage: {
        description:
            'The Platform page for platform-wide settings. Always on for platform admins.',
        example: 'Switch features on or off later.',
    },
    activityLog: {
        description: 'The audit trail: who did what, and when.',
        example: 'See who changed a role yesterday.',
    },
    appSettings: {
        description:
            'Platform-wide behaviour settings such as email verification and multi-factor sign-in.',
        example: 'Turn on email verification later, once email works.',
    },
    dashboard: {
        description: 'The landing page shown after sign-in.',
        example: 'Cards and charts on the home screen.',
    },
    dashboardAnalytics: {
        description:
            'Charts on the dashboard. They show sample data until a real analytics source is connected.',
        example: 'A "Sales this month" chart.',
    },
    changelog: {
        description: 'A page listing release notes.',
        example: "What's new in version 1.4.",
    },
    billing: {
        description:
            'A billing tab in account settings. Coming soon: it shows placeholder values today.',
        example: 'Plan and invoices.',
    },
    tickets: {
        description:
            'Support tickets that users raise and admins handle inside an organisation.',
        example: 'A user reports "I can\'t reset my password".',
    },
}
