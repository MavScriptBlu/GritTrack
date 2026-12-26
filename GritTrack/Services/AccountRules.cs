using System.ComponentModel.DataAnnotations;

namespace GritTrack.Services
{
    /// <summary>
    /// The rules for a new account, so the boxes turn pink before anything gets sent.
    /// the API checks the same rules (RegisterRequestDto.cs), so change both together.
    /// </summary>
    public static class AccountRules
    {
        /// <summary>The shortest password that works.</summary>
        public const int MinimumPasswordLength = 8;

        /// <summary>The longest password that works.</summary>
        public const int MaximumPasswordLength = 128;

        /// <summary>What's wrong with the email, or an empty string when it's fine.</summary>
        public static string CheckEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "Email is required.";

            return new EmailAddressAttribute().IsValid(email.Trim()) ? string.Empty : "That email doesn't look right.";
        }

        /// <summary>What's wrong with a brand new password, or an empty string when it's fine.</summary>
        public static string CheckNewPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return "Password is required.";

            return password.Length is >= MinimumPasswordLength and <= MaximumPasswordLength
                ? string.Empty
                : $"Password needs to be {MinimumPasswordLength} to {MaximumPasswordLength} characters.";
        }

        /// <summary>Makes sure they typed the same password twice.</summary>
        public static string CheckPasswordsMatch(string password, string passwordAgain)
            => password == passwordAgain ? string.Empty : "The two passwords don't match.";
    }
}
