using System.Reflection;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>
/// Feature code asks <c>IOrganisationPolicy</c>, never <c>AppSettings</c>, its repository or an
/// options type. Plain reflection over <c>Core.Application</c> — no architecture-test package.
/// Only the <c>Settings</c> feature (which edits <c>AppSettings</c> itself) is allow-listed.
/// </summary>
public sealed class ArchitectureTests
{
    private const string FeaturesNamespace = "Core.Application.Features.";
    private const string AllowedFeatureNamespace = "Core.Application.Features.Settings";

    private static readonly Assembly ApplicationAssembly = typeof(Core.Application.DependencyInjection).Assembly;

    // Password-complexity options used by validators; not an org policy yet. Move behind the
    // port when password rules become per-organisation, then drop this entry.
    private static readonly HashSet<string> AllowedOptionsTypes = ["PasswordPolicyOptions"];

    private static bool IsForbidden(Type t)
    {
        if (t.IsGenericType && t.GetGenericArguments().Any(IsForbidden)) return true;
        if (t.HasElementType && t.GetElementType() is { } e && IsForbidden(e)) return true;
        if (t == typeof(AppSettings) || t == typeof(IAppSettingsRepository)) return true;
        if (t.IsGenericType && t.GetGenericTypeDefinition().FullName?.StartsWith("Microsoft.Extensions.Options.IOptions", StringComparison.Ordinal) == true)
            return t.GetGenericArguments().Any(a => a.Name.EndsWith("PolicyOptions", StringComparison.Ordinal) && !AllowedOptionsTypes.Contains(a.Name));
        return t.Name.EndsWith("PolicyOptions", StringComparison.Ordinal) && !AllowedOptionsTypes.Contains(t.Name);
    }

    [Fact]
    public void Feature_classes_do_not_depend_on_AppSettings_its_repository_or_policy_options()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var violations = new List<string>();

        var featureTypes = ApplicationAssembly.GetTypes().Where(t =>
            t.Namespace is { } ns && ns.StartsWith(FeaturesNamespace, StringComparison.Ordinal) &&
            !ns.StartsWith(AllowedFeatureNamespace, StringComparison.Ordinal) &&
            t.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is null);

        foreach (var type in featureTypes)
        {
            var referenced = new List<Type>();
            foreach (var c in type.GetConstructors(all)) referenced.AddRange(c.GetParameters().Select(p => p.ParameterType));
            foreach (var f in type.GetFields(all)) referenced.Add(f.FieldType);
            foreach (var p in type.GetProperties(all)) referenced.Add(p.PropertyType);
            foreach (var m in type.GetMethods(all))
            {
                referenced.Add(m.ReturnType);
                referenced.AddRange(m.GetParameters().Select(p => p.ParameterType));
            }

            foreach (var bad in referenced.Where(IsForbidden).Distinct())
                violations.Add($"{type.FullName} -> {bad.Name}");
        }

        Assert.True(violations.Count == 0, "Feature code must ask IOrganisationPolicy instead:\n" + string.Join("\n", violations));
    }
}
