using Microsoft.AspNetCore.Identity;

namespace DiabetesEarlyDetection.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
}
