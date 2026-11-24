using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HaparootSpaceDataLayer.Context
{
    // Lets `dotnet ef migrations add` build the context without starting a web app.
    // The connection string here is never used to connect; real ones come from appsettings / secrets.
    public class DesignTimeContextFactory : IDesignTimeDbContextFactory<HaparotContext>
    {
        public HaparotContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<HaparotContext>()
                .UseSqlServer("Server=.;Database=HaparootDesignTime;Trusted_Connection=True;TrustServerCertificate=True")
                .Options;
            return new HaparotContext(options);
        }
    }
}
