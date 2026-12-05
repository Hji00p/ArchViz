namespace ArchViz.Application.Users;

/// <summary>The four roles of the app. Use these names in [Authorize] instead of string literals.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Visualizer = "Visualizer";
    public const string Client = "Client";

    public static readonly IReadOnlyList<string> All = [Admin, Manager, Visualizer, Client];
}
