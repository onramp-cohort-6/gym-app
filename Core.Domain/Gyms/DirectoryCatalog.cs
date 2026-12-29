namespace Core.Domain.Gyms;

/// <summary>One choice of a directory list: the code that is stored and sent, with its English and Arabic names.</summary>
public sealed record DirectoryOption(string Code, string NameEn, string NameAr);

/// <summary>
/// The fixed lists of the gym directory (M1.21-A): the cities a listed gym can be in and the amenities it can pick.
/// This is the only place to change them; clients read them from <c>GET /directory/options</c>. A stored code is never
/// renamed: add a new one instead, and do not remove a code that a gym may already have saved.
/// </summary>
public static class DirectoryCatalog
{
    public static readonly IReadOnlyList<DirectoryOption> Cities =
    [
        new("Beirut", "Beirut", "بيروت"),
        new("Tripoli", "Tripoli", "طرابلس"),
        new("Sidon", "Sidon", "صيدا"),
        new("Tyre", "Tyre", "صور"),
        new("Jounieh", "Jounieh", "جونية"),
        new("Byblos", "Byblos", "جبيل"),
        new("Zahle", "Zahle", "زحلة"),
        new("Baalbek", "Baalbek", "بعلبك"),
        new("Nabatieh", "Nabatieh", "النبطية"),
        new("Aley", "Aley", "عاليه"),
    ];

    public static readonly IReadOnlyList<DirectoryOption> Amenities =
    [
        new("Parking", "Parking", "موقف سيارات"),
        new("Showers", "Showers", "حمّامات للاستحمام"),
        new("Lockers", "Lockers", "خزائن"),
        new("Pool", "Pool", "مسبح"),
        new("Sauna", "Sauna", "ساونا"),
        new("SteamRoom", "Steam room", "غرفة بخار"),
        new("Cafe", "Cafe", "مقهى"),
        new("Wifi", "Wi-Fi", "واي فاي"),
        new("WomenOnlyArea", "Women-only area", "قسم خاص بالسيدات"),
    ];
}
