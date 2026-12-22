namespace RentACarPortal.Models
{
    public class Company
    {
        //id and links to other tables
        public int Id { get; set; }
        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
        public ICollection<Contract> Contracts { get; set; } = new List<Contract>();

        //login and account
        public string Username { get; set; } = string.Empty;
        //always the hash, never the real password
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsEmailVerified { get; set; }
        public string? VerificationTokenHash { get; set; }
        public DateTime? VerificationTokenExpiresAt { get; set; }
        public string? ResetTokenHash { get; set; }
        public DateTime? ResetTokenExpiresAt { get; set; }

        //the empty one is for ef, when it loads a row from the database
        public Company() { }

        public Company(string username, string email, string password)
        {
            Username = username;
            Password = password;
            Email = email;
        }
    }
}
