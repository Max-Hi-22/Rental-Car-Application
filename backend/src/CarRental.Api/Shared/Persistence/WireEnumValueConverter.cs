using CarRental.Api.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
namespace CarRental.Api.Shared.Persistence;
public sealed class WireEnumValueConverter<T>() : ValueConverter<T, string>(
    value => WireEnum<T>.Format(value), value => WireEnum<T>.Parse(value)) where T : struct, Enum { }
