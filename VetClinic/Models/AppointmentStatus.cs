using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public enum AppointmentStatus
    {
        [Display(Name = "Pending")]
        Pending = 0,

        [Display(Name = "Approved")]
        Approved = 1,

        [Display(Name = "Rejected")]
        Rejected = 2,

        [Display(Name = "Completed")]
        Completed = 3,

        [Display(Name = "Cancelled")]
        Cancelled = 4,

        // Set automatically: the request was still pending when its time came,
        // so nobody approved or rejected it (AppointmentExpiryService).
        [Display(Name = "Expired")]
        Expired = 5
    }
}
