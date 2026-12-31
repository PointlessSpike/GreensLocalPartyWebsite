using System.Security.Cryptography;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.Annotations;
using PdfSharp.Pdf.IO;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Services;

public class NominationPackService : INominationPackService
{
    private const string ContainerName = "nomination-paperwork";
    private static readonly HashSet<string> ManuallyPlacedTemplateFields =
    [
        "Date of election_2",
        "Date of election_3",
        "election",
        "add date of election"
    ];

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IBlobStorageService _blobStorage;
    private readonly GreensLocalPartyWebsiteContext _context;

    public NominationPackService(
        HttpClient httpClient,
        IConfiguration configuration,
        IBlobStorageService blobStorage,
        GreensLocalPartyWebsiteContext context)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _blobStorage = blobStorage;
        _context = context;
    }

    public async Task<CandidateNominationPack> GenerateAsync(
        Candidate candidate,
        Election election,
        CandidateNominationDetails candidateDetails,
        CandidateNominationOrganiserDetails organiserDetails,
        NominationCentralDetails centralDetails,
        string? generatedByUserId)
    {
        var templateUrl = _configuration["NominationPack:TemplateUrl"]
            ?? throw new InvalidOperationException("NominationPack:TemplateUrl is not configured.");

        var template = await _httpClient.GetByteArrayAsync(templateUrl);
        var templateSha256 = Convert.ToHexString(SHA256.HashData(template));
        var fieldValues = GetFieldValues(candidate, election, candidateDetails, organiserDetails, centralDetails);
        var fieldPlacements = GetFieldPlacements(template, fieldValues.Keys);

        await using var generatedStream = new MemoryStream();
        CreateFlattenedPack(template, fieldPlacements, fieldValues, generatedStream);
        generatedStream.Position = 0;

        var timestamp = DateTime.UtcNow;
        var fileStem = SanitizeFileName(candidate.Name);
        var fileName = $"{fileStem}-nomination-pack-{timestamp:yyyyMMdd-HHmmss}.pdf";
        var blobName = $"{election.Id}/{candidate.ID}/{fileName}";
        await _blobStorage.UploadAsync(generatedStream, ContainerName, blobName, "application/pdf");

        var pack = new CandidateNominationPack
        {
            CandidateId = candidate.ID,
            ElectionId = election.Id,
            BlobName = blobName,
            FileName = fileName,
            TemplateUrl = templateUrl,
            TemplateSha256 = templateSha256,
            GeneratedAt = timestamp,
            GeneratedByUserId = generatedByUserId
        };
        _context.CandidateNominationPacks.Add(pack);
        await _context.SaveChangesAsync();
        return pack;
    }

    private static IReadOnlyDictionary<string, string> GetFieldValues(
        Candidate candidate,
        Election election,
        CandidateNominationDetails candidateDetails,
        CandidateNominationOrganiserDetails organiserDetails,
        NominationCentralDetails centralDetails)
    {
        var candidateName = JoinName(candidateDetails.LegalForenames, candidateDetails.LegalSurname);
        var electionDate = election.PollingDay.ToString("dd/MM/yyyy");
        var agent = GetAgent(candidate, candidateDetails, organiserDetails, centralDetails);

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ELECTION OF COUNCILLORS  A COUNCILLOR for theRow1"] = organiserDetails.ElectoralArea,
            ["countydistrictLondon borough of Delete whichever is inappropriate"] = election.LocalAuthority,
            ["__NominationElectionDate"] = electionDate,
            ["Candidates surname"] = candidateDetails.LegalSurname,
            ["__CandidateTitle"] = candidateDetails.Title,
            ["add forenames in full"] = candidateDetails.LegalForenames,
            ["Commonly used surname if any"] = candidateDetails.CommonlyUsedSurname ?? string.Empty,
            ["Commonly used forenames if any"] = candidateDetails.CommonlyUsedForenames ?? string.Empty,
            ["Description if any Use no more than six words see note 5"] = organiserDetails.PartyDescription,
            ["ELECTION OF COUNCILLORS  A COUNCILLOR for theRow1_2"] = organiserDetails.ElectoralArea,
            ["__HomeAddressElectionDate"] = electionDate,
            ["__HomeAddressAuthority"] = election.LocalAuthority,
            ["Full name of candidate"] = candidateName,
            ["Home address in full"] = candidateDetails.HomeAddress,
            ["Full name of the person who will witness the candidates consent to nomination form"] = candidateDetails.WitnessName,
            ["Full home address of the person who will witness the candidates consent to nomination form"] = candidateDetails.WitnessHomeAddress,
            ["I name in full"] = candidateName,
            ["of the countydistrictLondon borough of"] = election.LocalAuthority,
            ["__ConsentElectionDate"] = electionDate,
            ["Date of birth"] = candidateDetails.DateOfBirth?.ToString("dd/MM/yyyy") ?? string.Empty,
            ["Witness name in full"] = candidateDetails.WitnessName,
            ["add electoral division/ward"] = organiserDetails.ElectoralArea,
            ["add ward/division name"] = organiserDetails.ElectoralArea,
            ["The candidate name in full"] = candidateName,
            ["add name of registerd political party"] = centralDetails.PartyName,
            ["add registered description or party name to be used on ballot paper"] = organiserDetails.PartyDescription,
            ["Date of election_4"] = electionDate,
            ["Date of election_5"] = electionDate,
            ["add ward/division"] = organiserDetails.ElectoralArea,
            ["Local government elections in England_3"] = organiserDetails.ElectoralArea,
            ["Candidates notification of their election agent"] = candidateName,
            ["Hereby declare that the name and address of my election agent is"] = agent.Name,
            ["Agents address in full"] = agent.HomeAddress ?? string.Empty,
            ["add agent's office address in full"] = agent.OfficeAddress ?? string.Empty,
            ["Mobile telephone"] = agent.Phone ?? string.Empty,
            ["Full name"] = candidateName,
            ["Email address_1"] = agent.Email ?? string.Empty,
            ["Email address_3"] = candidate.Email ?? string.Empty,
            ["Telephone number"] = candidate.Phone ?? string.Empty,
            ["Full name_2"] = agent.Name,
            ["Email address_2"] = agent.Email ?? string.Empty,
            ["Telephone number_2"] = agent.Phone ?? string.Empty
        };

        AddIf(values, "add name of proposer", organiserDetails.ProposerName);
        AddIf(values, "add name of seconder", organiserDetails.SeconderName);
        AddIf(values, "add polling district reference_1", organiserDetails.ProposerPollingDistrict);
        AddIf(values, "add polling district reference_2", organiserDetails.SeconderPollingDistrict);
        AddIf(values, "add elector number_1", organiserDetails.ProposerElectorNumber);
        AddIf(values, "add elector number_2", organiserDetails.SeconderElectorNumber);

        AddIf(values, "Addressa I am registered as a local government elector for the area of the countydistrictLondon borough named above",
            candidateDetails.QualifiesAsElector ? candidateDetails.ElectorQualifyingAddress : null);
        AddIf(values, "a I am registered as a local government elector for the area of the countydistrictLondon borough named above",
            candidateDetails.QualifiesAsElector ? "X" : null);
        AddIf(values, "Addressb I have during the whole of the preceding 12 months occupied as owner or tenant land or other premises in the area named above",
            candidateDetails.QualifiesThroughProperty ? candidateDetails.PropertyQualifyingAddress : null);
        AddIf(values, "b I have during the whole of the preceding 12 months occupied as owner or tenant land or other premises in the area named above",
            candidateDetails.QualifiesThroughProperty ? "X" : null);
        AddIf(values, "Addressc my principal or only place of work during the preceding 12 months has been in the countydistrictLondon borough named above",
            candidateDetails.QualifiesThroughWork ? candidateDetails.WorkQualifyingAddress : null);
        AddIf(values, "c my principal or only place of work during the preceding 12 months has been in the countydistrictLondon borough named above",
            candidateDetails.QualifiesThroughWork ? "X" : null);
        AddIf(values, "Addressd I have during the whole of the preceding 12 months resided in the countydistrict or London borough named above",
            candidateDetails.QualifiesThroughResidence ? candidateDetails.ResidenceQualifyingAddress : null);
        AddIf(values, "d I have during the whole of the preceding 12 months resided in the countydistrict or London borough named above",
            candidateDetails.QualifiesThroughResidence ? "X" : null);
        if (candidateDetails.WithholdHomeAddress)
        {
            AddIf(values, "insert name of relevant area2", candidateDetails.HomeAddressRelevantArea);
            AddIf(values, "insert name of country", candidateDetails.HomeAddressCountry);
        }

        values["__EmblemElectionDate"] = electionDate;
        values["Candidate name in"] = candidateName;
        values["description as on the Electoral"] = centralDetails.DefaultPartyEmblemName ?? string.Empty;
        return values;
    }

    private static void AddIf(IDictionary<string, string> values, string fieldName, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            values[fieldName] = value;
    }

    private static IReadOnlyDictionary<int, IReadOnlyList<FieldPlacement>> GetFieldPlacements(
        byte[] template,
        IEnumerable<string> fieldNames)
    {
        var requestedNames = fieldNames
            .Where(fieldName => !ManuallyPlacedTemplateFields.Contains(fieldName))
            .ToHashSet(StringComparer.Ordinal);
        var placements = new Dictionary<int, List<FieldPlacement>>();
        using var stream = new MemoryStream(template);
        var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);

        foreach (var fieldName in requestedNames)
        {
            var field = document.AcroForm?.Fields[fieldName];
            if (field is null)
                continue;

            foreach (var widget in GetWidgets(field))
            {
                var rectangle = widget.Elements.GetRectangle("/Rect");
                var pageIndex = FindPageIndex(document, widget.Elements.GetObject("/P"), rectangle);
                if (pageIndex is null)
                    continue;

                AddPlacement(placements, pageIndex.Value, fieldName, rectangle);
            }
        }

        // Some fields are both the widget and the field dictionary, so they have no child field.
        // Their page annotations provide the page association.
        for (var pageIndex = 0; pageIndex < document.Pages.Count; pageIndex++)
        {
            foreach (PdfAnnotation annotation in document.Pages[pageIndex].Annotations)
            {
                var fieldName = annotation.Elements.GetString("/T");
                if (requestedNames.Contains(fieldName))
                    AddPlacement(placements, pageIndex, fieldName, annotation.Elements.GetRectangle("/Rect"));
            }
        }

        return placements.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<FieldPlacement>)pair.Value);
    }

    private static IEnumerable<PdfDictionary> GetWidgets(PdfDictionary field)
    {
        var childFields = field.Elements.GetArray("/Kids");
        if (childFields is null || !childFields.Any())
        {
            yield return field;
            yield break;
        }

        foreach (var childField in childFields)
        {
            var childDictionary = childField switch
            {
                PdfReference reference => reference.Value as PdfDictionary,
                PdfDictionary dictionary => dictionary,
                _ => null
            };
            if (childDictionary is null)
                continue;

            foreach (var widget in GetWidgets(childDictionary))
                yield return widget;
        }
    }

    private static void AddPlacement(
        IDictionary<int, List<FieldPlacement>> placements,
        int pageIndex,
        string fieldName,
        PdfRectangle rectangle)
    {
        if (rectangle.X1 == rectangle.X2 || rectangle.Y1 == rectangle.Y2)
            return;

        if (!placements.TryGetValue(pageIndex, out var pagePlacements))
        {
            pagePlacements = [];
            placements.Add(pageIndex, pagePlacements);
        }

        if (pagePlacements.Any(placement => placement.Name == fieldName
            && placement.Left == rectangle.X1
            && placement.Bottom == rectangle.Y1
            && placement.Right == rectangle.X2
            && placement.Top == rectangle.Y2))
        {
            return;
        }

        pagePlacements.Add(new FieldPlacement(fieldName, rectangle.X1, rectangle.Y1, rectangle.X2, rectangle.Y2));
    }

    private static int? FindPageIndex(PdfDocument document, PdfObject? page, PdfRectangle rectangle)
    {
        if (page is not null)
        {
            var pageReference = PdfInternals.GetReference(page);
            if (pageReference is not null)
            {
                for (var index = 0; index < document.Pages.Count; index++)
                {
                    var candidateReference = PdfInternals.GetReference(document.Pages[index]);
                    if (candidateReference?.ObjectNumber == pageReference.ObjectNumber)
                        return index;
                }
            }
        }

        for (var index = 0; index < document.Pages.Count; index++)
        {
            foreach (PdfAnnotation annotation in document.Pages[index].Annotations)
            {
                var annotationRectangle = annotation.Elements.GetRectangle("/Rect");
                if (annotationRectangle.X1 == rectangle.X1
                    && annotationRectangle.Y1 == rectangle.Y1
                    && annotationRectangle.X2 == rectangle.X2
                    && annotationRectangle.Y2 == rectangle.Y2)
                {
                    return index;
                }
            }
        }

        return null;
    }

    private static void CreateFlattenedPack(
        byte[] template,
        IReadOnlyDictionary<int, IReadOnlyList<FieldPlacement>> fieldPlacements,
        IReadOnlyDictionary<string, string> fieldValues,
        Stream output)
    {
        using var templateStream = new MemoryStream(template);
        using var templateForm = XPdfForm.FromStream(templateStream);
        var document = new PdfDocument();

        for (var pageIndex = 0; pageIndex < templateForm.PageCount; pageIndex++)
        {
            templateForm.PageNumber = pageIndex + 1;
            var page = document.AddPage();
            page.Width = XUnit.FromPoint(templateForm.PointWidth);
            page.Height = XUnit.FromPoint(templateForm.PointHeight);

            using var graphics = XGraphics.FromPdfPage(page);
            graphics.DrawImage(templateForm, 0, 0, page.Width.Point, page.Height.Point);

            if (!fieldPlacements.TryGetValue(pageIndex, out var placements))
                placements = [];

            foreach (var placement in placements)
                DrawFieldValue(graphics, page.Height.Point, placement, fieldValues[placement.Name]);

            if (pageIndex == 4 && fieldValues.TryGetValue("__CandidateTitle", out var candidateTitle))
            {
                DrawCandidateTitleUnderline(graphics, candidateTitle);
            }

            DrawStatutoryOptionStrikes(graphics, pageIndex);

            if (pageIndex == 4 && fieldValues.TryGetValue("__NominationElectionDate", out var nominationElectionDate))
            {
                DrawFieldValue(
                    graphics,
                    page.Height.Point,
                    new FieldPlacement("__NominationElectionDate", 263.28, 622.56, 551.88, 644.28),
                    nominationElectionDate);
            }

            if (pageIndex == 6 && fieldValues.TryGetValue("__HomeAddressAuthority", out var authority))
            {
                DrawFieldValue(
                    graphics,
                    page.Height.Point,
                    new FieldPlacement("__HomeAddressAuthority", 270, 607, 560, 645),
                    authority);
            }

            if (pageIndex == 6 && fieldValues.TryGetValue("__HomeAddressElectionDate", out var homeAddressElectionDate))
            {
                ClearFieldArea(graphics, page.Height.Point, 225.96, 586.56, 558.36, 599.52);
                DrawFieldValue(
                    graphics,
                    page.Height.Point,
                    new FieldPlacement("__HomeAddressElectionDate", 233.96, 586.56, 558.36, 599.52),
                    homeAddressElectionDate);
            }

            if (pageIndex == 15 && fieldValues.TryGetValue("__EmblemElectionDate", out var emblemElectionDate))
            {
                DrawFieldValue(
                    graphics,
                    page.Height.Point,
                    new FieldPlacement("__EmblemElectionDate", 437, 499.92, 552, 540),
                    emblemElectionDate);
            }

            if (pageIndex == 8 && fieldValues.TryGetValue("__ConsentElectionDate", out var consentElectionDate))
            {
                DrawFieldValue(
                    graphics,
                    page.Height.Point,
                    new FieldPlacement("__ConsentElectionDate", 270.12, 657.6, 568, 676.2),
                    consentElectionDate);
            }
        }

        document.Save(output, closeStream: false);
    }

    private static void ClearFieldArea(
        XGraphics graphics,
        double pageHeight,
        double left,
        double bottom,
        double right,
        double top)
    {
        graphics.DrawRectangle(
            XBrushes.White,
            left + 1,
            pageHeight - top + 1,
            right - left - 2,
            top - bottom - 2);
    }

    private static void DrawFieldValue(XGraphics graphics, double pageHeight, FieldPlacement placement, string value)
    {
        placement = GetPlacementOverride(placement);
        var verticalOffset = placement.Name is "add name of proposer"
            or "add polling district reference_1"
            or "add elector number_1"
            or "add elector number_2"
            ? 3
            : placement.Name == "of the countydistrictLondon borough of"
                ? 4
                : 0;
        var rectangle = new XRect(
            placement.Left + 2,
            pageHeight - placement.Top + 1 + verticalOffset,
            placement.Right - placement.Left - 4,
            placement.Top - placement.Bottom - 2);
        if (rectangle.Width <= 0 || rectangle.Height <= 0)
            return;

        foreach (var fontSize in new[] { 10d, 9d, 8d, 7d, 6d, 5d, 4d })
        {
            var font = new XFont("Courier New", fontSize);
            var lines = WrapText(graphics, font, value, rectangle.Width);
            if (lines.Count * font.GetHeight() <= rectangle.Height)
            {
                var lineHeight = font.GetHeight();
                for (var index = 0; index < lines.Count; index++)
                {
                    graphics.DrawString(
                        lines[index],
                        font,
                        XBrushes.Black,
                        new XRect(rectangle.X, rectangle.Y + (index * lineHeight), rectangle.Width, lineHeight),
                        XStringFormats.TopLeft);

                    if (placement.Underline && index == 0)
                    {
                        var textWidth = graphics.MeasureString(lines[index], font).Width;
                        graphics.DrawLine(XPens.Black, rectangle.X, rectangle.Y + font.GetHeight(), rectangle.X + textWidth, rectangle.Y + font.GetHeight());
                    }
                }

                return;
            }
        }
    }

    private static void DrawCandidateTitleUnderline(XGraphics graphics, string title)
    {
        var (left, right, y) = title switch
        {
            "Mr" => (477.6d, 492.6d, 265.8d),
            "Mrs" => (496.4d, 517.8d, 265.8d),
            "Miss" => (521.4d, 545.4d, 265.8d),
            "Ms" => (477.6d, 496d, 281d),
            "Dr" => (499.6d, 515.6d, 281d),
            _ => (0d, 0d, 0d)
        };

        if (right > left)
            graphics.DrawLine(XPens.Black, left, y, right, y);
    }

    private static void DrawStatutoryOptionStrikes(XGraphics graphics, int pageIndex)
    {
        foreach (var (left, right, y) in pageIndex switch
        {
            // The forms are for a ward election in a district, so statutory alternatives are struck out.
            4 => new[]
            {
                (317.28d, 359.6d, 147.9d), // division
                (48.24d, 82d, 170.2d), // county
                (126d, 212.6d, 170.2d), // London borough
                (446.88d, 481d, 450.3d) // division in the proposer/seconder declaration
            },
            6 => new[]
            {
                (367.2d, 409.5d, 177.2d), // division
                (40.56d, 75d, 208.8d), // county
                (121d, 209.5d, 208.8d) // London borough
            },
            8 => new[]
            {
                (487.68d, 521.5d, 258.8d), // division
                (77.76d, 112d, 286.6d), // county
                (158d, 246.43d, 286.6d) // London borough
            },
            _ => []
        })
        {
            graphics.DrawLine(XPens.Black, left, y, right, y);
        }
    }

    private static FieldPlacement GetPlacementOverride(FieldPlacement placement) =>
        placement.Name switch
        {
            // On these statutory forms the widgets cover the printed labels, not the input cells.
            "I name in full" => placement with { Left = 270.12, Bottom = 623.04, Right = 568, Top = 641.64 },
            "of the countydistrictLondon borough of" => placement with { Left = 362.64, Bottom = 543.12, Right = 568, Top = 566.68 },
            "Date of election_4" => placement with { Left = 439.86, Bottom = 429.23, Right = 548.22, Top = 465.88 },
            "The candidate name in full" => placement with { Left = 242.51, Bottom = 386.03, Right = 552.15, Top = 421.70 },
            "add name of registerd political party" => placement with { Left = 242.16, Bottom = 339.879, Right = 550.183, Top = 379.479 },
            "add polling district reference_1" => placement with { Left = 441.822, Bottom = 272.133, Right = 496.182, Top = 296.024 },
            "electoral divisionward of the" => placement with { Underline = true },
            _ => placement
        };

    private static IReadOnlyList<string> WrapText(XGraphics graphics, XFont font, string value, double width)
    {
        var lines = new List<string>();
        foreach (var paragraph in value.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = string.Empty;
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var proposed = string.IsNullOrEmpty(line) ? word : $"{line} {word}";
                if (!string.IsNullOrEmpty(line) && graphics.MeasureString(proposed, font).Width > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = proposed;
                }
            }

            if (!string.IsNullOrEmpty(line))
                lines.Add(line);
        }

        return lines;
    }

    private sealed record FieldPlacement(string Name, double Left, double Bottom, double Right, double Top, bool Underline = false);

    private static (string Name, string? HomeAddress, string? OfficeAddress, string? Email, string? Phone) GetAgent(
        Candidate candidate,
        CandidateNominationDetails candidateDetails,
        CandidateNominationOrganiserDetails organiserDetails,
        NominationCentralDetails centralDetails)
    {
        if (organiserDetails.CandidateIsOwnElectionAgent)
            return (JoinName(candidateDetails.LegalForenames, candidateDetails.LegalSurname), candidateDetails.HomeAddress, candidateDetails.HomeAddress, candidate.Email, candidate.Phone);

        if (organiserDetails.UseCentralElectionAgent)
            return (centralDetails.ElectionAgentName ?? string.Empty, centralDetails.ElectionAgentAddress, centralDetails.ElectionAgentOfficeAddress, centralDetails.ElectionAgentEmail, centralDetails.ElectionAgentPhone);

        return (organiserDetails.ElectionAgentName ?? string.Empty, organiserDetails.ElectionAgentAddress, organiserDetails.ElectionAgentOfficeAddress, organiserDetails.ElectionAgentEmail, organiserDetails.ElectionAgentPhone);
    }

    private static string JoinName(string? forenames, string? surname) =>
        $"{forenames} {surname}".Trim();

    private static string SanitizeFileName(string value)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var sanitized = new string(value.Select(character => invalidCharacters.Contains(character) ? '-' : character).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "candidate" : sanitized;
    }
}
