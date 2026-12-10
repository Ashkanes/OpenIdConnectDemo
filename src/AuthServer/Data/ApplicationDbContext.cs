using Microsoft.EntityFrameworkCore;

namespace AuthServer.Data;

// OpenIddict موجودیت‌های خودش را از طریق UseOpenIddict() به این DbContext اضافه می‌کند
// (Application، Authorization، Token، Scope و ...).
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options);
