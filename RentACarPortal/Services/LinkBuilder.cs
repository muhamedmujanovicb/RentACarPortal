namespace RentACarPortal.Services
{
    //builds the links that go into emails, always from our own configured address
    public class LinkBuilder
    {
        private readonly string _baseUrl;

        public LinkBuilder(IConfiguration configuration)
        {
            _baseUrl = (configuration["App:PublicBaseUrl"]
                ?? throw new InvalidOperationException("App:PublicBaseUrl is not configured.")).TrimEnd('/');
        }

        public string WithToken(string path, string token) =>
            $"{_baseUrl}{path}?token={Uri.EscapeDataString(token)}";
    }
}