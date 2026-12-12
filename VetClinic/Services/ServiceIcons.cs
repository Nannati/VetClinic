namespace VetClinic.Services
{
    // A Bootstrap Icons name for a service or a specialty, picked by a word in its name.
    // Used on the home page and next to names in the tables.
    public static class ServiceIcons
    {
        public static string For(string name)
        {
            var n = name.ToLowerInvariant();
            if (n.Contains("vaccin")) return "shield-plus";
            if (n.Contains("dental") || n.Contains("teeth")) return "emoji-smile";
            if (n.Contains("groom")) return "scissors";
            if (n.Contains("spay") || n.Contains("neuter") || n.Contains("surgery")) return "bandaid";
            if (n.Contains("exam") || n.Contains("check")) return "clipboard2-pulse";
            return "heart-pulse";
        }

        public static string ForSpecialty(string name)
        {
            var n = name.ToLowerInvariant();
            if (n.Contains("surgery")) return "bandaid";
            if (n.Contains("derma") || n.Contains("skin")) return "droplet-half";
            if (n.Contains("exotic") || n.Contains("bird")) return "feather";
            if (n.Contains("small")) return "heart";
            if (n.Contains("dental")) return "emoji-smile";
            return "award";
        }
    }
}
