// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using MongoDB.Bson.Serialization.Attributes;

namespace BjjEire.Infrastructure.Features.Common;

internal sealed class DeactivationLock
{
    [BsonId]
    public string Id { get; set; } = string.Empty;

    [BsonElement("holder")]
    public string Holder { get; set; } = string.Empty;

    [BsonElement("leaseUntil")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime LeaseUntil { get; set; }
}
