using AssimilationSoftware.Buildster.Core.Interfaces;
using AssimilationSoftware.Buildster.Core.Utils;
using LibGit2Sharp;
using Moq;

namespace AssimilationSoftware.Buildster.UnitTests;

public class GitUtilsTests
{
    [Fact]
    public void Commit_OnlyCommitsRequestedFiles_AndPreservesOtherStagedChanges()
    {
        var repositoryPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(repositoryPath);

        try
        {
            Repository.Init(repositoryPath);
            using (var repository = new Repository(repositoryPath))
            {
                repository.Config.Set("user.name", "Buildster Tests");
                repository.Config.Set("user.email", "buildster-tests@example.com");

                var versionFile = Path.Combine(repositoryPath, "version.txt");
                var unrelatedFile = Path.Combine(repositoryPath, "unrelated.txt");
                File.WriteAllText(versionFile, "old version");
                File.WriteAllText(unrelatedFile, "old unrelated content");
                Commands.Stage(repository, new[] { "version.txt", "unrelated.txt" });

                var signature = new Signature("Buildster Tests", "buildster-tests@example.com", DateTimeOffset.Now);
                repository.Commit("Initial commit", signature, signature);

                File.WriteAllText(versionFile, "new version");
                File.WriteAllText(unrelatedFile, "new unrelated content");
                Commands.Stage(repository, "unrelated.txt");

                GitUtils.Commit(
                    repositoryPath,
                    new[] { versionFile },
                    "chore: Update release history and version 1.2.3",
                    new Mock<IStatusWriter>().Object);

                using var committedFile = new StreamReader(((Blob)repository.Head.Tip.Tree["version.txt"].Target).GetContentStream());
                Assert.Equal("new version", committedFile.ReadToEnd());
                Assert.True(repository.RetrieveStatus("unrelated.txt").HasFlag(FileStatus.ModifiedInIndex));
                Assert.Equal("chore: Update release history and version 1.2.3", repository.Head.Tip.MessageShort);
            }
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(repositoryPath, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            Directory.Delete(repositoryPath, recursive: true);
        }
    }
}
