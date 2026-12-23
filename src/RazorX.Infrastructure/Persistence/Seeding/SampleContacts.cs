using RazorX.Domain.Contacts;

namespace RazorX.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo contacts (famous computing pioneers with example.com emails) used to populate an empty database.
/// </summary>
/// <remarks>
/// 24 entries, so with a page size of 10 the demo shows "Load more" twice.
/// Delete this file (and the <c>SeedSampleData</c> setting) when you start a real app.
/// </remarks>
public static class SampleContacts
{
    /// <summary>Builds the sample contacts. The first two are marked as favorites.</summary>
    /// <returns>New, unsaved <see cref="Contact"/> entities.</returns>
    public static IReadOnlyList<Contact> Create()
    {
        (string First, string Last, string Company, string Phone)[] people =
        [
            ("Ada", "Lovelace", "Analytical Engines", "+44 20 7946 0001"),
            ("Grace", "Hopper", "US Navy", "+1 202 555 0102"),
            ("Alan", "Turing", "Bletchley Park", "+44 20 7946 0003"),
            ("Katherine", "Johnson", "NASA Langley", "+1 757 555 0104"),
            ("Edsger", "Dijkstra", "Eindhoven University", "+31 40 555 0105"),
            ("Margaret", "Hamilton", "MIT Instrumentation Lab", "+1 617 555 0106"),
            ("Donald", "Knuth", "Stanford", "+1 650 555 0107"),
            ("Barbara", "Liskov", "MIT CSAIL", "+1 617 555 0108"),
            ("Dennis", "Ritchie", "Bell Labs", "+1 908 555 0109"),
            ("Frances", "Allen", "IBM Research", "+1 914 555 0110"),
            ("Ken", "Thompson", "Bell Labs", "+1 908 555 0111"),
            ("Radia", "Perlman", "DEC", "+1 978 555 0112"),
            ("Tim", "Berners-Lee", "CERN", "+41 22 555 0113"),
            ("Hedy", "Lamarr", "Independent", "+1 310 555 0114"),
            ("John", "McCarthy", "Stanford AI Lab", "+1 650 555 0115"),
            ("Annie", "Easley", "NASA Glenn", "+1 216 555 0116"),
            ("Niklaus", "Wirth", "ETH Zurich", "+41 44 555 0117"),
            ("Adele", "Goldberg", "Xerox PARC", "+1 650 555 0118"),
            ("Linus", "Torvalds", "Linux Foundation", "+1 503 555 0119"),
            ("Evelyn", "Berezin", "Redactron", "+1 516 555 0120"),
            ("Roy", "Fielding", "UC Irvine", "+1 949 555 0121"),
            ("Sophie", "Wilson", "Acorn Computers", "+44 1223 555 022"),
            ("Anders", "Hejlsberg", "Microsoft", "+1 425 555 0123"),
            ("Carson", "Gross", "Big Sky Software", "+1 406 555 0124"),
        ];

        // Emails like "ada.lovelace@example.com" (hyphens dropped, normalized to lower-case by the entity).
        var contacts = people
            .Select(p => Contact.Create(
                p.First,
                p.Last,
                $"{p.First}.{p.Last}@example.com".Replace("-", string.Empty),
                p.Phone,
                p.Company))
            .ToList();

        contacts[0].ToggleFavorite();
        contacts[1].ToggleFavorite();

        return contacts;
    }
}
