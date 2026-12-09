/// <summary>
/// Nhiệm vụ: Khai báo các hằng số hệ thống dùng chung trong HangSoVaiTro.
/// </summary>
namespace HRM.Application.Constants;

public static class HangSoVaiTro
{
    public const string ADMIN = "ADMIN";
    public const string DIRECTOR = "DIRECTOR";
    public const string HR = "HR";
    public const string MANAGER = "MANAGER";
    public const string EMPLOYEE = "EMPLOYEE";
    public const string USER = "USER";

    public const string ALL_ADMIN = "ADMIN,DIRECTOR";
    public const string ALL_MANAGERS = "ADMIN,DIRECTOR,MANAGER,HR";

    public static bool IsAdmin(string? role) => role == ADMIN || role == DIRECTOR;
    public static bool IsAdminOrHR(string? role) => role == ADMIN || role == DIRECTOR || role == HR;
    public static bool IsManager(string? role) => role == ADMIN || role == DIRECTOR || role == MANAGER || role == HR;
}

public static class RoleConstants
{
    public const string ADMIN = HangSoVaiTro.ADMIN;
    public const string DIRECTOR = HangSoVaiTro.DIRECTOR;
    public const string HR = HangSoVaiTro.HR;
    public const string MANAGER = HangSoVaiTro.MANAGER;
    public const string EMPLOYEE = HangSoVaiTro.EMPLOYEE;
    public const string USER = HangSoVaiTro.USER;

    public const string ALL_ADMIN = HangSoVaiTro.ALL_ADMIN;
    public const string ALL_MANAGERS = HangSoVaiTro.ALL_MANAGERS;

    public static bool IsAdmin(string? role) => HangSoVaiTro.IsAdmin(role);
    public static bool IsAdminOrHR(string? role) => HangSoVaiTro.IsAdminOrHR(role);
    public static bool IsManager(string? role) => HangSoVaiTro.IsManager(role);
}

