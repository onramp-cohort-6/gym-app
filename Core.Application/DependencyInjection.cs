using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Core.Application.Common;
using Core.Application.Common.Behaviors;
using Core.Application.Common.Authorization;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Application.Common.Phone;
using Core.Application.Common.Policy;

namespace Core.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CapabilityBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(FeatureBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(EmailVerificationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(EmailVerificationEnforcementBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CredentialsChangeEnforcementBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PasswordChangeEnforcementBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(SupportSessionRestrictionBehavior<,>));

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IUserScopeAuthorizer, UserScopeAuthorizer>();
        services.AddScoped<IUserLookupService, UserLookupService>();
        services.AddScoped<IRoleManagementGuard, RoleManagementGuard>();
        services.AddScoped<IServiceRegistry, ServiceRegistry>();
        services.AddScoped<IOrganisationPolicy, OrganisationPolicy>();
        services.AddSingleton<IEmailServiceHealth, EmailServiceHealth>();
        services.AddScoped<IVerificationCodeIssuer, VerificationCodeIssuer>();
        services.AddScoped<IPhoneVerificationCodeIssuer, PhoneVerificationCodeIssuer>();
        services.AddScoped<IPasswordResetCodeIssuer, PasswordResetCodeIssuer>();
        services.AddScoped<INewDeviceLoginAlerter, NewDeviceLoginAlerter>();
        services.AddScoped<IGymNotifier, GymNotifier>();
        services.AddScoped<Features.Booking.IAttendanceMarker, Features.Booking.AttendanceMarker>();
        services.AddScoped<Features.Booking.Jobs.BookingJobGyms>();
        services.AddScoped<IGymMembershipEvents, NoOpGymMembershipEvents>();
        services.AddScoped<Features.Points.Jobs.PointsJobGyms>();
        services.AddScoped<Features.Points.Badges.IBadgeAwarder, Features.Points.Badges.BadgeAwarder>();

        return services;
    }
}
