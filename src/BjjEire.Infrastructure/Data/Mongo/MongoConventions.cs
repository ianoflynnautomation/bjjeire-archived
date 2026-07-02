// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Infrastructure.Data.Mongo;

public static class MongoConventions
{
    private static bool s_registered;
    private static readonly Lock RegistrationLock = new();

    public static void Register()
    {
        lock (RegistrationLock)
        {
            if (s_registered)
                return;

            BsonSerializer.RegisterSerializer(
                new DictionaryInterfaceImplementerSerializer<Dictionary<int, int>>(
                    DictionaryRepresentation.ArrayOfArrays));

            ConventionPack pack =
            [
                new IgnoreExtraElementsConvention(true),
                new CamelCaseElementNameConvention(),
                new EnumRepresentationConvention(BsonType.String),
            ];
            ConventionRegistry.Register("BjjEireConventions", pack, _ => true);

            s_registered = true;
        }
    }
}
