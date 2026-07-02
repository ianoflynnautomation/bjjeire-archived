// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;
using BjjEire.Domain.Entities.Gyms;
using BjjEire.Domain.Entities.Stores;

namespace BjjEire.Infrastructure.Data.Mongo;

public static class MongoCollectionNaming
{
    private static readonly Dictionary<Type, string> PinnedNames = new()
    {
        [typeof(Gym)] = "Gym",
        [typeof(BjjEvent)] = "BjjEvent",
        [typeof(Competition)] = "Competition",
        [typeof(Store)] = "Store",
    };

    public static string For<T>() => For(typeof(T));

    public static string For(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        return PinnedNames.TryGetValue(entityType, out string? name) ? name : entityType.Name;
    }
}
