namespace RentACarPortal.Services
{
    //one place for the password rules, used by sign-up and password reset
    public static class PasswordRules
    {
        public const int MinLength = 8;
        public const int MaxLength = 128;

        //returns an error message, or null if the password is fine
        public static string? Validate(string? password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength || password.Length > MaxLength)
                return $"Password must be between {MinLength} and {MaxLength} characters.";

            return null;
        }
    }
}