using System.Runtime.InteropServices;

internal static partial class Native
{
    private const string LibName = "github_scraper";

    [StructLayout(LayoutKind.Sequential)]
    internal struct GitHubRepoStatsFfi
    {
        public IntPtr stars;
        public IntPtr watching;
        public IntPtr forks;
        public IntPtr releases;
        public IntPtr used;
        public IntPtr contributors;
        public IntPtr error;
        public int success;
    }

    [LibraryImport(LibName, EntryPoint = "get_github_repo_stats", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial GitHubRepoStatsFfi GetGitHubRepoStats(string url);

    [LibraryImport(LibName, EntryPoint = "free_github_repo_stats")]
    internal static partial void FreeGitHubRepoStats(GitHubRepoStatsFfi stats);

    internal static string PtrToStringUtf8OrEmpty(IntPtr ptr)
        => ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(ptr) ?? string.Empty;
}