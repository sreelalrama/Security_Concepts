namespace CookieAuthDemo.Models;

/// <summary>
/// Represents a pre-defined user for the mock authentication store.
/// </summary>
public class MockUser
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int SeniorityYears { get; set; }
}
