using System.Diagnostics;
using System.Text;
using System.Security.Cryptography;

const string prenomFileHeader = "sexe;preusuel;annais;nombre";
const string prenomIndexHeader = "sexe;prenom;nombre";

const string dataDir = @"..\data";
const string sourceFile = @"..\data\nat2022.csv";

var chrono = Stopwatch.StartNew();

var prenomEntries = File.ReadLines(sourceFile, Encoding.UTF8)
                        .Skip(1)
                        .Select(PrenomEntry.FromCsv)
                        .ToArray();

List<PrenomEntry> indexPrenomEntries = [];

var entriesByPrenom = prenomEntries.GroupBy(e => (e.Sexe, e.Prenom));
foreach (var ((sexe, prenom), entries) in entriesByPrenom.Select(g => (g.Key, g)))
{
    var aggregateEntry = new PrenomEntry
    {
        Sexe = sexe,
        Prenom = prenom,
        Annee = "XXXX",
        Nombre = entries.Sum(e => e.Nombre)
    };

    File.WriteAllLines(aggregateEntry.GetPrenomFilePath(dataDir),
                       entries.Select(e => e.ToCsvLine()).Prepend(prenomFileHeader),
                       Encoding.UTF8);

    indexPrenomEntries.Add(aggregateEntry);
}

var indexFileContent = indexPrenomEntries.OrderByDescending(e => e.Nombre)
                                         .Select(e => $"{e.Sexe};{e.Prenom};{e.Nombre}")
                                         .Prepend(prenomIndexHeader);
File.WriteAllLines(Path.Combine(dataDir, "index-prenoms.csv"), indexFileContent, Encoding.UTF8);

var entriesByAnnee = prenomEntries.GroupBy(e => e.Annee);
var anneesDirPath = Path.Combine(dataDir, "annees");
Directory.CreateDirectory(anneesDirPath);

foreach (var (annee, entries) in entriesByAnnee.Select(g => (g.Key, g)))
{
    if (int.TryParse(annee, out var _))
    {
        var anneeFilePath = Path.Combine(anneesDirPath, $"{annee}.csv");
        var fileContent = entries.OrderByDescending(e => e.Nombre)
                                 .Select(e => e.ToCsvLine())
                                 .Prepend(prenomFileHeader);
        File.WriteAllLines(anneeFilePath, fileContent, Encoding.UTF8);
    }
}

chrono.Stop();
Console.WriteLine($"Traitement terminé en {chrono.Elapsed.TotalSeconds:#0.0} secondes.");

readonly struct PrenomEntry
{
    public string Prenom { get; init; }
    public string Sexe { get; init; }
    public string Annee { get; init; } // l'année peut avoir la valeur XXXX
    public int Nombre { get; init; }

    public static PrenomEntry FromCsv(string csvLine)
    {
        // sexe;preusuel;annais;nombre
        var lineSpan = csvLine.AsSpan();
        var parts = lineSpan.Split(';');

        parts.MoveNext();
        var sexe = new string(lineSpan[parts.Current]);
        parts.MoveNext();
        var prenom = new string(lineSpan[parts.Current]);
        parts.MoveNext();
        var annee = new string(lineSpan[parts.Current]);
        parts.MoveNext();
        var nombre = lineSpan[parts.Current];

        return new PrenomEntry
        {
            Sexe = sexe,
            Prenom = prenom,
            Annee = annee,
            Nombre = int.Parse(nombre),
        };
    }

    public string ToCsvLine() => $"{Sexe};{Prenom};{Annee};{Nombre}";

    public string GetPrenomFilePath(string dataDir)
    {
        var hashBytes = SHA1.HashData(Encoding.UTF8.GetBytes($"{Sexe};{Prenom}"));
        var prenomHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
        var baseDirPath = dataDir;
        for (int i = 0; i < 2; i++)
        {
            baseDirPath = Path.Combine(baseDirPath, prenomHash[i].ToString());
            Directory.CreateDirectory(baseDirPath);
        }

        return Path.Combine(baseDirPath, $"{prenomHash}.csv");
    }
}