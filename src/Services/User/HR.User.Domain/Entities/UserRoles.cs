namespace HR.User.Domain.Entities;


public static class UserRoles
{
    public const string Admin = "Admin";
    public const string HRManager = "HRManager";
    public const string Employee = "Employee";

    public static readonly IReadOnlyList<string> All = new List<string>
    {
        Admin, HRManager, Employee
    };

    public static bool IsValid(string role) => All.Contains(role);
}
