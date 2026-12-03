using SmartEnum.Internal;

namespace SmartEnum.SystemTextJson.Tests;

internal sealed class OrderStatus : SmartEnum<OrderStatus, int>, ISmartEnumGenerated<OrderStatus>
{
    public static readonly OrderStatus Pending = new(nameof(Pending), 1);
    public static readonly OrderStatus Processing = new(nameof(Processing), 2);
    private static readonly OrderStatus[] Instances = [Pending, Processing];

    private OrderStatus(string name, int value)
        : base(name, value)
    {
    }

    static ReadOnlySpan<OrderStatus> ISmartEnumGenerated<OrderStatus>.GetInstances()
        => Instances;
}

internal sealed class Priority : SmartEnum<Priority, string>, ISmartEnumGenerated<Priority>
{
    public static readonly Priority High = new(nameof(High), "premium");
    public static readonly Priority Low = new(nameof(Low), "basic");
    private static readonly Priority[] Instances = [High, Low];

    private Priority(string name, string value)
        : base(name, value)
    {
    }

    static ReadOnlySpan<Priority> ISmartEnumGenerated<Priority>.GetInstances()
        => Instances;
}

internal sealed class TicketId : SmartEnum<TicketId, Guid>, ISmartEnumGenerated<TicketId>
{
    public static readonly TicketId Default =
        new(nameof(Default), Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private static readonly TicketId[] Instances = [Default];

    private TicketId(string name, Guid value)
        : base(name, value)
    {
    }

    static ReadOnlySpan<TicketId> ISmartEnumGenerated<TicketId>.GetInstances()
        => Instances;
}

/// <summary>
/// Domain with no instances; first registry access throws <see cref="SmartEnumValidationException"/>.
/// Hand-written (not generator-emitted) so an empty catalog remains representable under ADR-003.
/// </summary>
internal sealed class EmptyStatus : SmartEnum<EmptyStatus, int>, ISmartEnumGenerated<EmptyStatus>
{
    private EmptyStatus(string name, int value)
        : base(name, value)
    {
    }

    static ReadOnlySpan<EmptyStatus> ISmartEnumGenerated<EmptyStatus>.GetInstances()
        => [];
}
