using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MessMate.Infrastructure.Persistence;

/// <summary>
/// Saves every <see cref="DateTime"/> as UTC and marks it as UTC when it is read back. A time that came
/// without a zone (for example from JSON) is taken as UTC, like the rest of the app does.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
