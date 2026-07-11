// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Globalization;
using System.Text;

using BjjEire.Domain.Enums;

namespace BjjEire.Application.Features.BjjEvents.Caching;

public static class BjjEventCacheKeys
{
    public const string Tag = "bjjevents";

    private static readonly CompositeFormat AllComposite = CompositeFormat.Parse("BjjEvents_All_Page{0}_PageSize{1}_County{2}_Types{3}_IncludeInactive{4}");
    private static readonly CompositeFormat ByIdComposite = CompositeFormat.Parse("BjjEvents_Id{0}");

    public static string All(int page, int pageSize, County? county, IReadOnlyCollection<BjjEventType>? types, bool includeInactive)
    {
        string countyCachePart = (county?.ToString() ?? "None").ToLowerInvariant();
        string typesCachePart = types is { Count: > 0 }
            ? string.Join('-', types.Order()).ToLowerInvariant()
            : "none";
        return string.Format(CultureInfo.InvariantCulture, AllComposite, page, pageSize, countyCachePart, typesCachePart, includeInactive);
    }

    public static string ById(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return string.Format(CultureInfo.InvariantCulture, ByIdComposite, id);
    }
}
