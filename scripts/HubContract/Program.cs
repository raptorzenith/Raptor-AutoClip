using System.Security.Cryptography;
using System.Text.Json;
using RaptorHub;

var file = new FileInfo(args.Single());
using var metadata = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(file.DirectoryName!, "raptor.json")));
var m = metadata.RootElement;
string Get(string key) => m.GetProperty(key).GetString()!;
var version = Get("version");
using var stream = file.OpenRead();
var product = new Product(Get("id"),Get("name"),Get("author"),Get("category"),
    m.GetProperty("description").GetProperty("fr").GetString()!,
    m.GetProperty("description").GetProperty("en").GetString()!,
    "portable","win-x64",version,"Alpha","https://www.raptordev.eu/",
    $"https://github.com/{Get("repository")}/releases/download/v{version}/{file.Name}",
    file.Length,Convert.ToHexString(SHA256.HashData(stream)));
if (file.Name != $"RaptorAutoClip-Portable-x64-v{version}.exe")throw new InvalidDataException();
try { product.Validate(); }
catch(InvalidDataException) { Console.WriteLine("Pinned Hub rejects this source as expected."); return; }
throw new Exception("Source policy changed: repeat review before enabling Hub actions.");
