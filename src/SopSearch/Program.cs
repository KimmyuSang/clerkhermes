using SopSearch.Data;

var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SopSearch");
Directory.CreateDirectory(folder);
var repo = new SopRepository(Path.Combine(folder, "sops.db"));

// Importing is command-line only, so no web page can change the data.
if (args is ["import", var file])
{
    Console.WriteLine($"Imported {repo.ImportXml(file)} SOPs.");
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5080"); // this computer only
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/search", (string? q) => repo.Search(q));
app.MapGet("/api/sops/{code}", (string code) =>
    repo.Get(code) is { } sop ? Results.Ok(sop) : Results.NotFound());
app.Run();
