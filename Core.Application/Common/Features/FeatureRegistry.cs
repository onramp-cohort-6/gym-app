namespace Core.Application.Common.Features;

/// <summary>A feature that can be switched on or off at platform, organisation and membership level.</summary>
public sealed record FeatureDefinition(string Key, string Title, string Group);

/// <summary>
/// The single code list of switchable starter features. Adding a feature means adding one entry here
/// and gating its endpoints/handlers with <c>IFeatureGate</c>.
/// Inventory features are NOT listed here: the inventory project registers them through its own seam (phase 7).
/// </summary>
public static class FeatureRegistry
{
    public static class Keys
    {
        public const string SignUp = "signUp";
        public const string InviteByEmail = "inviteByEmail";
        public const string SocialLogin = "socialLogin";
        public const string PasswordReset = "passwordReset";
        public const string PhoneLogin = "phoneLogin";

        public const string MfaTotp = "mfa.totp";
        public const string MfaEmail = "mfa.email";
        public const string MfaSms = "mfa.sms";
        public const string MfaWhatsApp = "mfa.whatsapp";
        public const string MfaPush = "mfa.push";
        public const string Sessions = "sessions";
        public const string AccountDataExport = "accountDataExport";
        public const string AccountDeletion = "accountDeletion";
        public const string EmailVerification = "emailVerification";

        public const string NotificationsInbox = "notifications.inbox";
        public const string NotificationsCompose = "notifications.compose";
        public const string NotificationsSent = "notifications.sent";
        public const string NotificationsChannelEmail = "notifications.channel.email";
        public const string NotificationsChannelSms = "notifications.channel.sms";
        public const string NotificationsChannelWhatsApp = "notifications.channel.whatsapp";
        public const string NotificationsChannelPush = "notifications.channel.push";

        public const string WorkspaceCreation = "workspaceCreation";
        public const string WorkspaceSwitcher = "workspaceSwitcher";
        public const string WorkspaceDomains = "workspaceDomains";
        public const string WorkspacePasswordPolicy = "workspacePasswordPolicy";

        public const string Users = "users";
        public const string UsersForceAdd = "usersForceAdd";
        public const string Roles = "roles";
        public const string Permissions = "permissions";

        public const string PlatformPage = "platformPage";
        public const string ActivityLog = "activityLog";
        public const string AppSettings = "appSettings";
        public const string ApiKeys = "apiKeys";

        public const string Dashboard = "dashboard";
        public const string DashboardAnalytics = "dashboardAnalytics";
        public const string Changelog = "changelog";
        public const string Billing = "billing";

        public const string Tickets = "tickets";

        // Gym modules (docs/gym/er-diagrams.md). No switch row means on, AI keys included; gym.memberships and
        // gym.accounting start off through a platform row (migrations TurnMembershipsOffByDefault, TurnAccountingOffByDefault).
        public const string GymCheckIn = "gym.checkIn";
        public const string GymChallenges = "gym.challenges";
        public const string GymShop = "gym.shop";
        public const string GymServices = "gym.services";
        public const string GymSocial = "gym.social";
        public const string GymChat = "gym.chat";
        public const string GymTrainTogether = "gym.trainTogether";
        public const string GymReports = "gym.reports";
        public const string GymComeback = "gym.comeback";
        public const string GymAiAssistant = "gym.ai.assistant";
        public const string GymAiBuddyMatching = "gym.ai.buddyMatching";
        public const string GymAiCoach = "gym.ai.coach";
        public const string GymMemberships = "gym.memberships";
        public const string GymAccounting = "gym.accounting";
    }

    public static IReadOnlyList<FeatureDefinition> All { get; } =
    [
        new(Keys.SignUp, "Public sign-up", "Access"),
        new(Keys.InviteByEmail, "Invite by email", "Access"),
        new(Keys.SocialLogin, "Social sign-in", "Access"),
        new(Keys.PasswordReset, "Password reset by email", "Access"),
        new(Keys.PhoneLogin, "Sign in with a phone number", "Access"),

        new(Keys.MfaTotp, "Authenticator app (TOTP)", "Security"),
        new(Keys.MfaEmail, "MFA by email", "Security"),
        new(Keys.MfaSms, "MFA by SMS", "Security"),
        new(Keys.MfaWhatsApp, "MFA by WhatsApp", "Security"),
        new(Keys.MfaPush, "MFA by push", "Security"),
        new(Keys.Sessions, "Sessions list", "Security"),
        new(Keys.AccountDataExport, "Account data export", "Security"),
        new(Keys.AccountDeletion, "Account deletion", "Security"),
        new(Keys.EmailVerification, "Email verification", "Security"),

        new(Keys.NotificationsInbox, "Notifications inbox", "Notifications"),
        new(Keys.NotificationsCompose, "Compose notifications", "Notifications"),
        new(Keys.NotificationsSent, "Sent notifications", "Notifications"),
        new(Keys.NotificationsChannelEmail, "Notifications by email", "Notifications"),
        new(Keys.NotificationsChannelSms, "Notifications by SMS", "Notifications"),
        new(Keys.NotificationsChannelWhatsApp, "Notifications by WhatsApp", "Notifications"),
        new(Keys.NotificationsChannelPush, "Notifications by push", "Notifications"),

        new(Keys.WorkspaceCreation, "Create organisations (self-serve)", "Organisations"),
        new(Keys.WorkspaceSwitcher, "Organisation switcher", "Organisations"),
        new(Keys.WorkspaceDomains, "Organisation email domains", "Organisations"),
        new(Keys.WorkspacePasswordPolicy, "Organisation password policy", "Organisations"),

        new(Keys.Users, "Users", "Users and access"),
        new(Keys.UsersForceAdd, "Add users without invite", "Users and access"),
        new(Keys.Roles, "Roles", "Users and access"),
        new(Keys.Permissions, "Permissions", "Users and access"),

        new(Keys.PlatformPage, "Platform page", "Administration"),
        new(Keys.ActivityLog, "Activity log", "Administration"),
        new(Keys.AppSettings, "App settings", "Administration"),
        new(Keys.ApiKeys, "API keys", "Administration"),

        new(Keys.Dashboard, "Dashboard", "Dashboard and content"),
        new(Keys.DashboardAnalytics, "Dashboard analytics", "Dashboard and content"),
        new(Keys.Changelog, "Changelog", "Dashboard and content"),
        new(Keys.Billing, "Billing", "Dashboard and content"),

        new(Keys.Tickets, "Support tickets", "Support"),

        new(Keys.GymCheckIn, "Check-in and points", "Gym"),
        new(Keys.GymChallenges, "Challenges", "Gym"),
        new(Keys.GymShop, "Gym shop", "Gym"),
        new(Keys.GymServices, "Services and booking", "Gym"),
        new(Keys.GymSocial, "Social feed", "Gym"),
        new(Keys.GymChat, "Chat", "Gym"),
        new(Keys.GymTrainTogether, "Train together", "Gym"),
        new(Keys.GymReports, "Reports and moderation", "Gym"),
        new(Keys.GymComeback, "Comeback engine", "Gym"),
        new(Keys.GymAiAssistant, "AI assistant", "Gym AI"),
        new(Keys.GymAiBuddyMatching, "AI buddy matching", "Gym AI"),
        new(Keys.GymAiCoach, "AI coach", "Gym AI"),
        new(Keys.GymMemberships, "Membership plans and subscriptions", "Gym"),
        new(Keys.GymAccounting, "Accounting", "Gym"),
    ];

    public static bool IsKnown(string key) => All.Any(f => f.Key == key);
}
