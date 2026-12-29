using System.Text;

namespace Pacific.Core.Passwords;

internal static class PasswordText
{
    /// <summary>
    /// Puts a password into Unicode form C, so that it matches however the keyboard composed it.
    /// Returns false for text that is not valid Unicode.
    /// </summary>
    public static bool TryNormalize(string password, out string normalized)
    {
        try
        {
            normalized = password.Normalize(NormalizationForm.FormC);
            return true;
        }
        catch (ArgumentException)
        {
            normalized = "";
            return false;
        }
    }
}
