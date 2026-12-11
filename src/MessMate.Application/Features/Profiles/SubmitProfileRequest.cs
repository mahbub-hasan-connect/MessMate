using System.ComponentModel.DataAnnotations;

namespace MessMate.Application.Features.Profiles;

/// <summary>
/// Request body for submitting or updating personal profile info (FR-REG-02).
/// These attributes give a friendly 400 response for obviously missing fields;
/// the Domain entity still re-validates everything (format, length) regardless
/// of what passes model binding, so the rules live in one place either way.
/// </summary>
public sealed record SubmitProfileRequest(
    [Required] string FullName,
    [Required] string Phone,
    [Required] string HomeAddress,
    [Required] string GuardianName,
    [Required] string GuardianPhone,
    [Required] string EmergencyContactName,
    [Required] string EmergencyContactPhone,
    string? Institution);
