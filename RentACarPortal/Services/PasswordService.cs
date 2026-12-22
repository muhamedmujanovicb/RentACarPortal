using Microsoft.AspNetCore.Identity;


namespace RentACarPortal.Services
{
    public class PasswordService
    {
        private readonly PasswordHasher<object> _hasher = new();

        //slow and salted on purpose, so a stolen database doesn't give away the passwords
        public string Hash(string password)
        {
            return _hasher.HashPassword(new object(), password);
        }

        public bool Verify(string storedHash, string? providedPassword)
        {
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(providedPassword)) return false;
            try
            {
                var result = _hasher.VerifyHashedPassword(new object(), storedHash, providedPassword);
                return result != PasswordVerificationResult.Failed;
            }
            //what's stored isn't a real hash, so nothing can match it
            catch (FormatException)
            {
                return false;
            }
           
        }
    }
}
