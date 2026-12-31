using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
public sealed class WardDataController(IWebHostEnvironment environment) : Controller
{
    private string DataDirectory => Path.Combine(environment.ContentRootPath, "storage", "ward-data");

    [HttpGet]
    public IActionResult Index()
    {
        var directory = DataDirectory;
        ViewBag.HasBoundaries = System.IO.File.Exists(Path.Combine(directory, "wards.geojson"));
        ViewBag.HasPostcodeMappings = System.IO.File.Exists(Path.Combine(directory, "postcode-ward.csv"));
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? boundaries, IFormFile? postcodeMappings)
    {
        if (boundaries == null && postcodeMappings == null)
        {
            ModelState.AddModelError(string.Empty, "Select at least one file to upload.");
            return View("Index");
        }

        Directory.CreateDirectory(DataDirectory);

        if (boundaries != null)
        {
            if (!boundaries.FileName.EndsWith(".geojson", StringComparison.OrdinalIgnoreCase) &&
                !boundaries.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(boundaries), "Ward boundaries must be a GeoJSON file.");
            }
            else
            {
                using var document = await JsonDocument.ParseAsync(boundaries.OpenReadStream());
                if (!document.RootElement.TryGetProperty("type", out var type) ||
                    !string.Equals(type.GetString(), "FeatureCollection", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(boundaries), "The GeoJSON file must contain a FeatureCollection.");
                }
                else
                {
                    await SaveAsync(boundaries, "wards.geojson");
                }
            }
        }

        if (postcodeMappings != null)
        {
            if (!postcodeMappings.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(postcodeMappings), "Postcode mappings must be a CSV file.");
            }
            else
            {
                var content = await ReadPostcodeCsvAsync(postcodeMappings);
                if (content == null)
                    ModelState.AddModelError(nameof(postcodeMappings), "CSV must contain postcode and ward columns with at least one data row.");
                else
                    await System.IO.File.WriteAllTextAsync(Path.Combine(DataDirectory, "postcode-ward.csv"), content, Encoding.UTF8);
            }
        }

        if (!ModelState.IsValid)
            return View("Index");

        TempData["Success"] = "Ward data uploaded.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SaveAsync(IFormFile file, string name)
    {
        await using var output = System.IO.File.Create(Path.Combine(DataDirectory, name));
        await file.CopyToAsync(output);
    }

    private static async Task<string?> ReadPostcodeCsvAsync(IFormFile file)
    {
        using var reader = new StreamReader(file.OpenReadStream());
        var lines = new List<string>();
        while (await reader.ReadLineAsync() is { } line)
        {
            if (!string.IsNullOrWhiteSpace(line))
                lines.Add(line.Trim());
        }

        if (lines.Count < 2)
            return null;

        var headers = lines[0].Split(',').Select(header => header.Trim().ToLowerInvariant()).ToArray();
        var postcodeIndex = Array.IndexOf(headers, "postcode");
        var wardIndex = Array.IndexOf(headers, "ward");
        var wardNameIndex = Array.IndexOf(headers, "ward_name");
        var wardCodeIndex = Array.IndexOf(headers, "ward_code");
        var selectedWardIndex = wardNameIndex >= 0 ? wardNameIndex : wardIndex >= 0 ? wardIndex : wardCodeIndex;

        if (postcodeIndex < 0 || selectedWardIndex < 0)
            return null;

        var validRows = lines.Skip(1)
            .Select(line => line.Split(',').Select(value => value.Trim().Trim('"')).ToArray())
            .Where(columns => columns.Length > Math.Max(postcodeIndex, selectedWardIndex))
            .Where(columns => !string.IsNullOrWhiteSpace(columns[postcodeIndex]) &&
                              !string.IsNullOrWhiteSpace(columns[selectedWardIndex]))
            .Select(columns => $"{columns[postcodeIndex].Replace(" ", string.Empty).ToUpperInvariant()},{columns[selectedWardIndex]}")
            .ToList();

        return validRows.Count == 0 ? null : $"postcode,ward{Environment.NewLine}{string.Join(Environment.NewLine, validRows)}{Environment.NewLine}";
    }
}
