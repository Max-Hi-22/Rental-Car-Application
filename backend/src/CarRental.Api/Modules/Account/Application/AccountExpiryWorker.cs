using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Application;
public sealed class AccountExpiryWorker(IServiceScopeFactory scopes,IConfiguration config,ILogger<AccountExpiryWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!config.GetValue<bool>("Account:EnableExpiryWorker"))return;
        while(!stoppingToken.IsCancellationRequested){
            try{
                Guid[] ids;using(var scope=scopes.CreateScope()){
                    var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var day=AccountPolicy.LocalDate(scope.ServiceProvider.GetRequiredService<IClock>().UtcNow);
                    ids=await db.Set<IdentityDocument>().AsNoTracking().Where(x=>x.IsCurrent&&x.DocumentStatus==DocumentStatus.Approved&&x.ExpiresOn!=null&&x.ExpiresOn<day).Select(x=>x.AccountId).Distinct().ToArrayAsync(stoppingToken);
                }
                foreach(var id in ids){using var scope=scopes.CreateScope();try{await scope.ServiceProvider.GetRequiredService<AccountManagementService>().RefreshExpiredAsync(id,stoppingToken);}catch(Exception e) when(e is not OperationCanceledException){logger.LogError(e,"Account expiry processing failed for {AccountId}",id);}}
            }catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){return;}catch(Exception e){logger.LogError(e,"Account expiry scan failed");}
            await Task.Delay(TimeSpan.FromMinutes(1),stoppingToken);
        }
    }
}
