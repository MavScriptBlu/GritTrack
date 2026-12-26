namespace GritTrack.Api.Services;

/// <summary>Who is making this request. Everything that touches courses asks this, so nobody gets anybody else's.</summary>
public interface ICurrentAccount
{
    /// <summary>The signed in account's id. Null only when login is turned off, where courses don't belong to anyone.</summary>
    Guid? OwnerId { get; }
}
