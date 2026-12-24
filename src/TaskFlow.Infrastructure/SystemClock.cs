using TaskFlow.Application.Abstractions;

namespace TaskFlow.Infrastructure;

internal sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
