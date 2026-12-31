using System.Reflection;
using PdfSharp.Fonts;

namespace GreensLocalPartyWebsite.Services;

public sealed class PdfSharpFontResolver : IFontResolver
{
    private const string FaceName = "LiberationMono-Regular";
    private static readonly Lazy<byte[]> FontData = new(LoadFontData);

    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(FaceName, bold, italic);

    public byte[] GetFont(string faceName)
    {
        if (!string.Equals(faceName, FaceName, StringComparison.Ordinal))
            throw new ArgumentException($"Unknown font face '{faceName}'.", nameof(faceName));

        return FontData.Value;
    }

    private static byte[] LoadFontData()
    {
        const string resourceName = "GreensLocalPartyWebsite.Resources.Fonts.LiberationMono-Regular.ttf";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded font resource '{resourceName}' was not found.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
