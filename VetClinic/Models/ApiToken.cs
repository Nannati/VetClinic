using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A personal access token. Programs (the REST API clients and AI assistants using
    // the MCP server) send it instead of an email and password.
    public class ApiToken
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        // A label the user chooses, e.g. "Claude Desktop".
        [Required(ErrorMessage = "{0} is required."), StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        // Only the SHA-256 hash is stored, never the token itself
        // (like a password: a stolen database doesn't reveal the tokens).
        [Required, StringLength(64)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastUsedAt { get; set; }
    }
}
