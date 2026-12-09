using AssimilationSoftware.Buildster.Core.Interfaces;
using LibGit2Sharp;
using System.Diagnostics;

namespace AssimilationSoftware.Buildster.Core.Utils;

public static class GitUtils
{
    public static void Commit(string path, IEnumerable<string> files, string message, IStatusWriter statusWriter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        using var gitRepo = new Repository(ExtensionMethods.PathExpandCombine(path));
        var workingDirectory = Path.GetFullPath(gitRepo.Info.WorkingDirectory);
        var relativePaths = files
            .Select(file =>
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(file);
                var fullPath = Path.GetFullPath(file, workingDirectory);
                if (!File.Exists(fullPath))
                {
                    throw new FileNotFoundException($"Cannot commit missing file {file}.", fullPath);
                }

                var relativePath = Path.GetRelativePath(workingDirectory, fullPath);
                if (Path.IsPathRooted(relativePath)
                    || relativePath == ".."
                    || relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"File {file} is outside the repository at {workingDirectory}.", nameof(files));
                }

                return relativePath.Replace(Path.DirectorySeparatorChar, '/');
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (relativePaths.Length == 0)
        {
            throw new ArgumentException("At least one file is required for a commit.", nameof(files));
        }

        RunGit(workingDirectory, ["add", "--", .. relativePaths]);
        RunGit(workingDirectory, ["commit", "--only", "-m", message, "--", .. relativePaths]);
        statusWriter?.Write($"Committed {relativePaths.Length} file(s): {message}");
    }

    public static void Tag(string path, VersionNumber versionNumber, IStatusWriter statusWriter)
    {
        string tagString = $"Build.{versionNumber}";
        try
        {
            var gitRepo = new Repository(ExtensionMethods.PathExpandCombine(path));
            if (gitRepo.Tags[tagString] != null)
            {
                statusWriter?.Write($"Tag {tagString} already exists in repository at {path}");
                return;
            }
            gitRepo.ApplyTag(tagString);
            if (gitRepo.Network.Remotes.FirstOrDefault(r => r.Name == "origin") == null)
            {
                statusWriter?.Write($"No remote named 'origin' found in repository at {path}. Skipping push of tag {tagString}.");
                return;
            }
            gitRepo.Network.Push(gitRepo.Network.Remotes.FirstOrDefault(r => r.Name == "origin"), $"refs/tags/{tagString}");
        }
        catch (Exception ex)
        {
            statusWriter?.Write($"Error tagging repository at {path} with tag {tagString}: {ex.Message}");
            throw;
        }
    }

    private static void RunGit(string workingDirectory, IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start Git.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(standardOutput, standardError);

        if (process.ExitCode != 0)
        {
            var details = string.Join(Environment.NewLine, new[] { standardOutput.Result, standardError.Result }
                .Where(output => !string.IsNullOrWhiteSpace(output)));
            throw new InvalidOperationException($"Git {string.Join(" ", arguments)} failed with exit code {process.ExitCode}: {details}");
        }
    }

    public static IEnumerable<string> GetRecentGitHistory(string path, int daysBack = 7)
    {
        using var gitRepo = new Repository(ExtensionMethods.PathExpandCombine(path));

        // Retrieve the main branch (or master as fallback if needed)
        var mainBranch = gitRepo.Branches["main"] ?? gitRepo.Branches["master"];
        if (mainBranch == null)
        {
            yield break;
        }

        var cutoffDate = DateTimeOffset.Now.AddDays(-daysBack);

        // Query commits starting from the tip of main branch
        var commits = mainBranch.Commits
            .Where(c => c.Committer.When >= cutoffDate)
            .OrderByDescending(c => c.Committer.When)
            .ToList();

        foreach (var commit in commits)
        {
            var tags = gitRepo.Tags.Where(t => t.Target.Id == commit.Id).Select(t => t.FriendlyName);
            var tagString = tags.Any() ? $" [{string.Join(", ", tags)}]" : string.Empty;
            yield return $"{commit.Sha.Substring(0, 7)} - {commit.MessageShort}{tagString}";
        }
    }
}