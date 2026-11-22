using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Users;

public sealed record SetUserRolesRequest([Required] IReadOnlyList<string> Roles);

/// <param name="Until">Null unblocks the user.</param>
public sealed record SetUserLockoutRequest(DateTimeOffset? Until);
