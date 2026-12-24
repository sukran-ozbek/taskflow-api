namespace TaskFlow.Application.Abstractions;

/// <summary>Abstracts the system clock so timestamps can be asserted in tests.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
