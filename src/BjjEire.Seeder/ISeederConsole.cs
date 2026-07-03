// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder;

internal interface ISeederConsole
{
    void Out(string message);

    void Error(string message);
}

internal sealed class SystemSeederConsole : ISeederConsole
{
    public void Out(string message) => Console.Out.WriteLine(message);

    public void Error(string message) => Console.Error.WriteLine(message);
}
