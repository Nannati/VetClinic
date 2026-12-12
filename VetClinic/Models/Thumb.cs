namespace VetClinic.Models
{
    // A small picture next to a name in a list (Views/Shared/_Thumb.cshtml):
    // the photo if there is one, otherwise the icon, otherwise the initials of Name.
    public record Thumb(string? PhotoUrl, string? Icon, string? Name = null, bool Round = false, bool Small = false);
}
