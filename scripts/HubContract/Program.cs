using System.Security.Cryptography;
using System.Text.Json;
using RaptorHub;

var file = new FileInfo(args.Single());
using var metadata = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(file.DirectoryName!, "raptor.json")));
var m = metadata.RootElement;
string Get(string key) => m.GetProperty(key).GetString()!;
var version = Get("version");
using var stream = file.OpenRead();
var product = new Product(Get("id"), Get("name"), Get("author"), Get("category"),
    m.GetProperty("description").GetProperty("fr").GetString()!,
    m.GetProperty("description").GetProperty("en").GetString()!,
    "portable", "win-x64", version, "Alpha", "https://www.raptordev.eu/",
    $"https://github.com/{Get("repository")}/releases/download/v{version}/{file.Name}",
    file.Length, Convert.ToHexString(SHA256.HashData(stream)));
if (file.Name != $"RaptorAutoClip-Portable-x64-v{version}.exe") throw new InvalidDataException();
if (!Store.Valid(file.FullName, product) ||
    Store.Valid(file.FullName, product with { Bytes = product.Bytes + 1 }) ||
    Store.Valid(file.FullName, product with { Sha256 = new string('0', 64) }))
    throw new InvalidDataException("Hub integrity check");
if (!product.Newer(product with { Version = "0.1.0-alpha.2" }) ||
   product.Newer(product with { Version = "0.1.0" })) throw new InvalidDataException("Version order");
var request = new { schemaVersion = 1, reviewRequired = true, hubRevision = "23efc4cdfca9a04423eb7bd5266b1f5e0d26a3ac", product };
File.WriteAllText(Path.Combine(file.DirectoryName!, "hub-review.json"),
    JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
Console.WriteLine("Store.Valid: original accepted, incorrect length and hash rejected. SemVer OK.");
try { product.Validate(); }
catch (InvalidDataException) { Console.WriteLine("Pinned Hub rejects this source as expected."); return; }
throw new Exception("Source policy changed: repeat review before enabling Hub actions.");
