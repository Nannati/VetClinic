namespace VetClinic.Data
{
    // Role names used everywhere in the app, e.g. [Authorize(Roles = Roles.Admin)].
    // Keeping them in one place avoids typos in strings.
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Veterinarian = "Veteriner";
        public const string Member = "Uye";

        public static readonly string[] All = [Admin, Veterinarian, Member];
    }
}
