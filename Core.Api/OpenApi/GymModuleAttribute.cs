namespace Core.Api.OpenApi;

/// <summary>The module tags of the gym contract (docs/gym/api-contract.md, "Module tags").</summary>
public enum GymModuleTag
{
    M1,
    M2,
    M3,
    M4,
    M5,
    M6,
    M7,
    M8,
    M9,
    M10,
    M11,
    Platform,
}

/// <summary>
/// Puts every operation of a controller under one module tag. <c>GymContractTransformer</c> reads it before its
/// controller-name map, so a new gym controller needs no edit to the transformer.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class GymModuleAttribute(GymModuleTag module) : Attribute
{
    /// <summary>The module tag of the controller's operations.</summary>
    public GymModuleTag Module { get; } = module;
}
