using SopSearch.Data;
using Xunit;

public class SopRepositoryTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory().FullName;
    private readonly SopRepository _repo;

    public SopRepositoryTests()
    {
        _repo = new SopRepository(Path.Combine(_dir, "test.db"));
        Import("Password reset", "Verify identity first.");
    }

    private void Import(string title, string body)
    {
        var path = Path.Combine(_dir, "in.xml");
        File.WriteAllText(path, $"<sops><sop code='IT-001' title='{title}'><body>{body}</body></sop></sops>");
        _repo.ImportXml(path);
    }

    [Fact]
    public void Finds_partial_words() => Assert.Single(_repo.Search("pass"));

    [Fact]
    public void Special_characters_do_not_break_search() => Assert.Empty(_repo.Search("\" OR ( *"));

    [Fact]
    public void Reimport_replaces_old_text()
    {
        Import("Badge request", "Ask your supervisor.");
        Assert.Empty(_repo.Search("password"));
        Assert.Single(_repo.Search("badge"));
    }

    public void Dispose() => Directory.Delete(_dir, true);
}
