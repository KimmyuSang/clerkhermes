using System.Xml.Linq;
using Microsoft.Data.Sqlite;

namespace SopSearch.Data;

public record SearchHit(string Code, string Title, string Snippet);
public record Sop(string Code, string Title, string Body);

/// <summary>ADO.NET access to SOPs, indexed with SQLite FTS5.</summary>
public class SopRepository
{
    private readonly string _connectionString;

    public SopRepository(string dbPath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath, Pooling = false }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS sops(id INTEGER PRIMARY KEY, code TEXT UNIQUE NOT NULL, title TEXT NOT NULL, body TEXT NOT NULL);
            CREATE VIRTUAL TABLE IF NOT EXISTS sops_fts USING fts5(code, title, body, content='sops', content_rowid='id', tokenize='porter unicode61');
            CREATE TRIGGER IF NOT EXISTS sops_ai AFTER INSERT ON sops BEGIN
              INSERT INTO sops_fts(rowid,code,title,body) VALUES(new.id,new.code,new.title,new.body); END;
            CREATE TRIGGER IF NOT EXISTS sops_au AFTER UPDATE ON sops BEGIN
              INSERT INTO sops_fts(sops_fts,rowid,code,title,body) VALUES('delete',old.id,old.code,old.title,old.body);
              INSERT INTO sops_fts(rowid,code,title,body) VALUES(new.id,new.code,new.title,new.body); END;
            """;
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(_connectionString);
        db.Open();
        return db;
    }

    /// <summary>Adds or updates every SOP in an XML file, all or nothing.</summary>
    public int ImportXml(string path)
    {
        var sops = XDocument.Load(path).Root!.Elements("sop").Select(e => new Sop(
            Required((string?)e.Attribute("code"), "code"),
            Required((string?)e.Attribute("title"), "title"),
            Required((string?)e.Element("body"), "body"))).ToList();

        using var db = Open();
        using var tx = db.BeginTransaction();
        foreach (var sop in sops)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO sops(code,title,body) VALUES($code,$title,$body)
                ON CONFLICT(code) DO UPDATE SET title=excluded.title, body=excluded.body
                """;
            cmd.Parameters.AddWithValue("$code", sop.Code);
            cmd.Parameters.AddWithValue("$title", sop.Title);
            cmd.Parameters.AddWithValue("$body", sop.Body);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return sops.Count;
    }

    private static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new InvalidDataException($"A SOP is missing its {name}.") : value.Trim();

    public List<SearchHit> Search(string? query)
    {
        var hits = new List<SearchHit>();
        // Quote each word so user input is never read as FTS5 syntax; * allows partial words.
        var terms = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => $"\"{t.Replace("\"", "\"\"")}\"*");
        var match = string.Join(" ", terms);
        if (match.Length == 0) return hits;

        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT code, title, snippet(sops_fts, 2, char(2), char(3), '…', 24)
            FROM sops_fts WHERE sops_fts MATCH $match
            ORDER BY bm25(sops_fts, 5.0, 10.0, 1.0) LIMIT 25
            """;
        cmd.Parameters.AddWithValue("$match", match);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            hits.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        return hits;
    }

    public Sop? Get(string code)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT code,title,body FROM sops WHERE code=$code";
        cmd.Parameters.AddWithValue("$code", code);
        using var r = cmd.ExecuteReader();
        return r.Read() ? new(r.GetString(0), r.GetString(1), r.GetString(2)) : null;
    }
}
