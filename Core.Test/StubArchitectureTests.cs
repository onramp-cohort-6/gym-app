using System.Reflection;
using Core.Api.Common.Responses;
using Core.Api.Stubs;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Core.Test;

/// <summary>
/// Rules for the contract stubs (S0.1 #63, S0.2 #64), by reflection over <c>Core.Api</c>; no Docker. Every action of a
/// gym stub controller is a <c>[Stub]</c> (so <c>Stubs:Enabled</c> switches it off), and every <c>[Stub]</c> action
/// declares its envelope type so the generated clients get a typed schema.
/// </summary>
public sealed class StubArchitectureTests
{
    private const string GymControllersNamespace = "Core.Api.Controllers.Gym";

    private static readonly Assembly ApiAssembly = typeof(StubAttribute).Assembly;

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null);

    private static IEnumerable<Type> Controllers() =>
        ApiAssembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t));

    /// <summary>Every public action of a <c>*StubsController</c> under <c>Core.Api.Controllers.Gym</c> carries <c>[Stub]</c>.</summary>
    [Fact]
    public void Every_action_of_a_gym_stubs_controller_is_a_stub()
    {
        var missing = Controllers()
            .Where(t => t.Namespace?.StartsWith(GymControllersNamespace, StringComparison.Ordinal) == true
                        && t.Name.EndsWith("StubsController", StringComparison.Ordinal))
            .SelectMany(t => Actions(t).Select(m => (Controller: t, Action: m)))
            .Where(x => x.Action.GetCustomAttribute<StubAttribute>() is null)
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        Assert.True(missing.Count == 0, "Stub controller actions without [Stub]: " + string.Join(", ", missing));
    }

    /// <summary>Every <c>[Stub]</c> action returns <c>ActionResult&lt;BaseResponse&gt;</c> or <c>ActionResult&lt;BaseResponse&lt;T&gt;&gt;</c>.</summary>
    [Fact]
    public void Every_stub_action_returns_a_typed_envelope()
    {
        var wrong = Controllers()
            .SelectMany(t => Actions(t).Select(m => (Controller: t, Action: m)))
            .Where(x => x.Action.GetCustomAttribute<StubAttribute>() is not null && !IsTypedEnvelope(x.Action.ReturnType))
            .Select(x => $"{x.Controller.Name}.{x.Action.Name} returns {x.Action.ReturnType.Name}")
            .ToList();

        Assert.True(wrong.Count == 0, "Stub actions without a typed envelope: " + string.Join(", ", wrong));
    }

    /// <summary>The envelope check itself: accepts the two envelope forms and rejects an untyped result.</summary>
    [Fact]
    public void The_envelope_check_accepts_only_typed_envelopes()
    {
        Assert.True(IsTypedEnvelope(typeof(ActionResult<BaseResponse>)));
        Assert.True(IsTypedEnvelope(typeof(ActionResult<BaseResponse<string>>)));
        Assert.False(IsTypedEnvelope(typeof(IActionResult)));
        Assert.False(IsTypedEnvelope(typeof(ActionResult<string>)));
    }

    private static bool IsTypedEnvelope(Type returnType)
    {
        if (!returnType.IsGenericType || returnType.GetGenericTypeDefinition() != typeof(ActionResult<>))
        {
            return false;
        }

        var value = returnType.GetGenericArguments()[0];
        return value == typeof(BaseResponse)
               || (value.IsGenericType && value.GetGenericTypeDefinition() == typeof(BaseResponse<>));
    }
}
