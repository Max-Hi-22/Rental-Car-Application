using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Identity;
namespace CarRental.Api.Modules.Account.Application;
public sealed class DemoAdminSeeder(UserManager<ApplicationUser> users,IUnitOfWork uow,ISharedLock locks,AccountStateWriter writer,IClock clock,IConfiguration config,IWebHostEnvironment environment)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if(!environment.IsDevelopment())throw new InvalidOperationException("Demo admin seeding is development-only.");
        var email=AccountPolicy.Email(config["Account:DemoAdminEmail"]??throw new InvalidOperationException("Configure demo admin email."));
        var password=config["Account:DemoAdminPassword"]??throw new InvalidOperationException("Configure demo admin password.");AccountPolicy.Password(password);
        await uow.ExecuteAsync(async token=>{
            await locks.AcquireAsync($"account-email:{Convert.ToHexString(AccountPolicy.Hash(email)).ToLowerInvariant()}",token);
            var existing=await users.FindByEmailAsync(email);
            if(existing!=null){if(existing.IsDemo&&await users.IsInRoleAsync(existing,RoleNames.Admin))return true;throw new InvalidOperationException("Refusing to promote an existing account to admin.");}
            var user=new ApplicationUser{Id=Guid.NewGuid(),Email=email,UserName=email,DisplayName="Demo Admin",EmailConfirmed=true,IsDemo=true,LockoutEnabled=true,CreatedAt=clock.UtcNow,UpdatedAt=clock.UtcNow};
            if(!(await users.CreateAsync(user,password)).Succeeded||!(await users.AddToRoleAsync(user,RoleNames.Admin)).Succeeded)throw new InvalidOperationException("Demo admin creation failed. Check password policy, DB and seeded roles.");
            await writer.RecordAsync(user,null,"DEMO_ADMIN_CREATED",token,false);return true;
        },ct);
    }
}
