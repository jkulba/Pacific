using System.Text;

namespace Pacific.Api;

internal static class PasswordInput
{
    /// <summary>
    /// Reads the first line of redirected input, or prompts twice without showing what is typed.
    /// Returns null if there is no input, or the two entries differ.
    /// </summary>
    public static string? Read()
    {
        if (Console.IsInputRedirected)
        {
            return Console.In.ReadLine();
        }

        var password = Prompt("Password: ");
        if (Prompt("Repeat password: ") != password)
        {
            Console.Error.WriteLine("The passwords don't match.");
            return null;
        }

        return password;
    }

    // The prompt goes to stderr, so that redirecting the output doesn't hide it.
    private static string Prompt(string text)
    {
        Console.Error.Write(text);
        var typed = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                // Both halves of a surrogate pair make one character.
                var length = typed.Length > 1 && char.IsLowSurrogate(typed[^1]) ? 2 : 1;
                typed.Length = Math.Max(0, typed.Length - length);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
            }
        }

        Console.Error.WriteLine();
        return typed.ToString();
    }
}
