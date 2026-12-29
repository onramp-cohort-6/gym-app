/// Models for the public directory routes in `docs/gym/api-contract.md`
/// ("M1 Gym discovery"). Only the public fields of a listed gym.
library;

/// One city or amenity of the fixed lists (`GET /directory/options`).
class DirectoryOption {
  const DirectoryOption({
    required this.code,
    required this.nameEn,
    required this.nameAr,
  });

  final String code;
  final String nameEn;
  final String nameAr;

  String name(String languageCode) => languageCode == 'ar' ? nameAr : nameEn;
}

class DirectoryOptions {
  const DirectoryOptions({required this.cities, required this.amenities});

  static const empty = DirectoryOptions(cities: [], amenities: []);

  final List<DirectoryOption> cities;
  final List<DirectoryOption> amenities;

  String cityName(String code, String languageCode) =>
      _name(cities, code, languageCode);

  String amenityName(String code, String languageCode) =>
      _name(amenities, code, languageCode);

  /// A code this app does not know is shown as it is.
  static String _name(
    List<DirectoryOption> options,
    String code,
    String languageCode,
  ) {
    for (final option in options) {
      if (option.code == code) return option.name(languageCode);
    }
    return code;
  }
}

/// What the list is narrowed by. All filters must match.
class DirectoryFilters {
  const DirectoryFilters({this.search = '', this.city, this.area = ''});

  /// Part of the name, the area or the city name.
  final String search;

  /// A city code.
  final String? city;

  /// Part of the area.
  final String area;

  bool get isEmpty => search.isEmpty && city == null && area.isEmpty;

  DirectoryFilters withSearch(String search) =>
      DirectoryFilters(search: search, city: city, area: area);

  DirectoryFilters withCity(String? city) =>
      DirectoryFilters(search: search, city: city, area: area);

  DirectoryFilters withArea(String area) =>
      DirectoryFilters(search: search, city: city, area: area);

  @override
  bool operator ==(Object other) =>
      other is DirectoryFilters &&
      other.search == search &&
      other.city == city &&
      other.area == area;

  @override
  int get hashCode => Object.hash(search, city, area);
}

/// One row of `GET /directory/gyms`.
class DirectoryGymRow {
  const DirectoryGymRow({
    required this.gymId,
    required this.name,
    required this.city,
    this.logoUrl,
    this.area,
  });

  final String gymId;
  final String name;
  final String? logoUrl;
  final String city;
  final String? area;
}

/// One page of `GET /directory/gyms`. [page] starts at 1.
class DirectoryPage {
  const DirectoryPage({
    required this.items,
    required this.page,
    required this.totalPages,
  });

  final List<DirectoryGymRow> items;
  final int page;
  final int totalPages;
}

/// One opening range of one day, in gym-local `HH:mm`.
class OpeningRange {
  const OpeningRange({
    required this.weekday,
    required this.opensAt,
    required this.closesAt,
  });

  /// [DateTime.monday] to [DateTime.sunday].
  final int weekday;
  final String opensAt;
  final String closesAt;

  bool get isAllDay => opensAt == '00:00' && closesAt == '23:59';
}

/// `GET /directory/gyms/{gymId}`.
class DirectoryGym extends DirectoryGymRow {
  const DirectoryGym({
    required super.gymId,
    required super.name,
    required super.city,
    required this.address,
    required this.latitude,
    required this.longitude,
    super.logoUrl,
    super.area,
    this.description,
    this.openingHours = const [],
    this.amenities = const [],
    this.phone,
  });

  final String? description;
  final String address;
  final double latitude;
  final double longitude;

  /// A day without a range is closed; an empty list means the gym did not give
  /// its hours.
  final List<OpeningRange> openingHours;

  /// Amenity codes.
  final List<String> amenities;

  /// Null unless the gym shows it.
  final String? phone;
}

/// The gym is not in the directory (404 `Directory.GymNotFound`). Anything else
/// that fails is a connection problem.
class DirectoryGymNotFoundException implements Exception {
  const DirectoryGymNotFoundException();
}
