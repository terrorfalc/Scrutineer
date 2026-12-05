using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Scrutineer.Web.Data;

public class ScrutineerDbContext(DbContextOptions<ScrutineerDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
}
