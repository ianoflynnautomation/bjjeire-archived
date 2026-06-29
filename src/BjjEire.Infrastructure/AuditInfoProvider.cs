// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Security.Claims;

using BjjEire.Application.Common.Interfaces;

namespace BjjEire.Infrastructure;

public class AuditInfoProvider(IHttpContextAccessor contextAccessor) : IAuditInfoProvider
{
    public DateTime GetCurrentDateTime() => DateTime.UtcNow;

    public string GetCurrentUser() =>
        contextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? contextAccessor.HttpContext?.User?.Identity?.Name
        ?? "system";

    public string GetCorrelationId() =>
        Activity.Current?.TraceId.ToString()
        ?? contextAccessor.HttpContext?.TraceIdentifier
        ?? Guid.NewGuid().ToString("N");
}
