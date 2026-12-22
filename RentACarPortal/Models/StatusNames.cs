namespace RentACarPortal.Models
{
        //constants instead of typed text, so a typo stops the build and not the app
        public static class VehicleStatus
        {
            public const string Available = "Available";
            public const string Pending = "Pending";
            public const string Rented = "Rented";
        }

        public static class ContractStatus
        {
            public const string Pending = "Pending";
            public const string Active = "Active";
            public const string Completed = "Completed";
            public const string Cancelled = "Cancelled";
            public const string Declined = "Declined";
            public const string Expired = "Expired";
    }
    
}
