namespace SutkiVMVCS.Data.Models;

public class AppRelease
{
    public int Id { get; set; }
    public int VersionCode { get; set; }
    public string VersionName { get; set; } = "";
    public string ReleaseNotes { get; set; } = "";
    public string FileName { get; set; } = "";
    public DateTime UploadedAt { get; set; }
}