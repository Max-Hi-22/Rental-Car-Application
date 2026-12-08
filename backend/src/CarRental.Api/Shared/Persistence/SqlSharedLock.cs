using System.Data;
using CarRental.Api.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace CarRental.Api.Shared.Persistence;
public sealed class SqlSharedLock(AppDbContext db) : ISharedLock, IVehicleScheduleLock
{
    public Task AcquireAsync(Guid vehicleIdentityId, CancellationToken cancellationToken)
        => AcquireAsync($"vehicle:{vehicleIdentityId:D}", cancellationToken);

    public async Task AcquireAsync(string resource, CancellationToken cancellationToken)
    {
        if (resource.Length > 255 || resource != resource.ToLowerInvariant())
            throw new ArgumentException("Use canonical lowercase lock keys.", nameof(resource));
        var transaction = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("A transaction is required for a shared lock.");
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = "sp_getapplock";
        command.CommandType = CommandType.StoredProcedure;
        void Add(string name, object value) {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name; parameter.Value = value; command.Parameters.Add(parameter);
        }
        Add("@Resource", resource);
        Add("@LockMode", "Exclusive");
        Add("@LockOwner", "Transaction");
        Add("@LockTimeout", 5000);
        Add("@DbPrincipal", "public");
        var result = command.CreateParameter();
        result.ParameterName = "@RETURN_VALUE";
        result.DbType = DbType.Int32;
        result.Direction = ParameterDirection.ReturnValue;
        command.Parameters.Add(result);
        await command.ExecuteNonQueryAsync(cancellationToken);
        if (Convert.ToInt32(result.Value) < 0)
            throw new TimeoutException($"Unable to acquire shared lock: {resource}.");
    }
}
