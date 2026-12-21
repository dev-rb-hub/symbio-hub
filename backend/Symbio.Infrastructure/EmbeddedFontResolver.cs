using System.Reflection;
using PdfSharp.Fonts;

namespace Symbio.Infrastructure;

// Serves bundled Source Sans 3 (SIL OFL 1.1) faces so PDF rendering does not depend on host-installed fonts.
public sealed class EmbeddedFontResolver : IFontResolver
{
    public const string FamilyName = "Source Sans 3";

    private const string RegularFace = "SourceSans3-Regular";
    private const string BoldFace = "SourceSans3-Bold";

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        => new(isBold ? BoldFace : RegularFace, false, isItalic);

    public byte[]? GetFont(string faceName)
    {
        var assembly = typeof(EmbeddedFontResolver).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith($".{faceName}.ttf", StringComparison.Ordinal));

        if (resourceName == null)
        {
            return null;
        }

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
