namespace MessMate.Domain.Enums;

/// <summary>Where an edit-permission request is in its lifecycle.</summary>
public enum PermissionStatus
{
    /// <summary>The member asked; the Manager has not decided yet.</summary>
    Requested = 0,

    /// <summary>The Manager granted it (it may still expire).</summary>
    Granted = 1,

    /// <summary>The Manager declined the request.</summary>
    Rejected = 2,

    /// <summary>The Manager took back a granted permission.</summary>
    Revoked = 3
}
