import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/infrastructure/api/directory_api.dart';

/// Where the directory gets its data. No account is needed for any of it.
///
/// The app uses [ApiGymDirectoryRepository]; [FakeGymDirectoryRepository] is for
/// tests.
abstract interface class GymDirectoryRepository {
  /// True while the data is sample data. The screens then show a banner.
  bool get usesSampleData;

  /// `GET /directory/options`: the fixed cities and amenities.
  Future<DirectoryOptions> getOptions();

  /// `GET /directory/gyms`, ordered by name. [page] starts at 1.
  Future<DirectoryPage> getGyms({
    required int page,
    required DirectoryFilters filters,
  });

  /// `GET /directory/gyms/{gymId}`. Throws a
  /// [DirectoryGymNotFoundException] for a gym that is not listed.
  Future<DirectoryGym> getGym(String gymId);
}

/// The anonymous directory routes of the API.
class ApiGymDirectoryRepository implements GymDirectoryRepository {
  const ApiGymDirectoryRepository(this._api);

  static const pageSize = 20;

  /// The longest search and area text the API takes.
  static const _maxText = 100;

  final DirectoryApi _api;

  @override
  bool get usesSampleData => false;

  @override
  Future<DirectoryOptions> getOptions() async {
    final options = await _api.options();
    DirectoryOption option(DirectoryOptionDto dto) =>
        DirectoryOption(code: dto.code, nameEn: dto.nameEn, nameAr: dto.nameAr);
    return DirectoryOptions(
      cities: options.cities.map(option).toList(),
      amenities: options.amenities.map(option).toList(),
    );
  }

  @override
  Future<DirectoryPage> getGyms({
    required int page,
    required DirectoryFilters filters,
  }) async {
    String? text(String value) {
      final trimmed = value.trim();
      if (trimmed.isEmpty) return null;
      return trimmed.length > _maxText
          ? trimmed.substring(0, _maxText)
          : trimmed;
    }

    final found = await _api.gyms(
      page: page,
      pageSize: pageSize,
      search: text(filters.search),
      city: filters.city,
      area: text(filters.area),
    );
    return DirectoryPage(
      items: [
        for (final row in found.items)
          DirectoryGymRow(
            gymId: row.gymId,
            name: row.name,
            logoUrl: row.logoUrl,
            city: row.city,
            area: row.area,
          ),
      ],
      page: found.page,
      totalPages: found.totalPages,
    );
  }

  @override
  Future<DirectoryGym> getGym(String gymId) async {
    final DirectoryGymDto gym;
    try {
      gym = await _api.gym(gymId);
    } on ApiException catch (error) {
      // An id that is not an id gets a 404 without a code.
      if (error.status == 404) throw const DirectoryGymNotFoundException();
      rethrow;
    }
    return DirectoryGym(
      gymId: gym.gymId,
      name: gym.name,
      logoUrl: gym.logoUrl,
      city: gym.city,
      area: gym.area,
      description: gym.description,
      address: gym.address,
      latitude: gym.latitude.toDouble(),
      longitude: gym.longitude.toDouble(),
      openingHours: [
        for (final range in gym.openingHours)
          if (_weekday(range.dayOfWeek) case final weekday?)
            OpeningRange(
              weekday: weekday,
              opensAt: range.opensAt,
              closesAt: range.closesAt,
            ),
      ],
      amenities: gym.amenities,
      phone: gym.phone,
    );
  }

  /// Null for a day this app does not know.
  static int? _weekday(DayOfWeek day) => switch (day) {
    DayOfWeekKnown(:final value) => switch (value) {
      DayOfWeekValue.monday => DateTime.monday,
      DayOfWeekValue.tuesday => DateTime.tuesday,
      DayOfWeekValue.wednesday => DateTime.wednesday,
      DayOfWeekValue.thursday => DateTime.thursday,
      DayOfWeekValue.friday => DateTime.friday,
      DayOfWeekValue.saturday => DateTime.saturday,
      DayOfWeekValue.sunday => DateTime.sunday,
    },
    DayOfWeekUnknown() => null,
  };
}

/// Stands in for the API, with the filtering rules of the contract.
class FakeGymDirectoryRepository implements GymDirectoryRepository {
  const FakeGymDirectoryRepository({
    this.latency = const Duration(milliseconds: 600),
    this.gyms = sampleGyms,
    this.pageSize = 20,
  });

  final Duration latency;
  final List<DirectoryGym> gyms;
  final int pageSize;

  @override
  bool get usesSampleData => true;

  @override
  Future<DirectoryOptions> getOptions() async {
    await Future<void>.delayed(latency);
    return sampleOptions;
  }

  @override
  Future<DirectoryPage> getGyms({
    required int page,
    required DirectoryFilters filters,
  }) async {
    await Future<void>.delayed(latency);
    final search = filters.search.trim().toLowerCase();
    final area = filters.area.trim().toLowerCase();
    bool has(String? text, String part) =>
        (text ?? '').toLowerCase().contains(part);
    final found =
        [
          for (final gym in gyms)
            if ((filters.city == null || gym.city == filters.city) &&
                (area.isEmpty || has(gym.area, area)) &&
                (search.isEmpty ||
                    has(gym.name, search) ||
                    has(gym.area, search) ||
                    has(sampleOptions.cityName(gym.city, 'en'), search) ||
                    has(sampleOptions.cityName(gym.city, 'ar'), search)))
              gym,
        ]..sort((a, b) {
          final byName = a.name.toLowerCase().compareTo(b.name.toLowerCase());
          return byName != 0 ? byName : a.gymId.compareTo(b.gymId);
        });
    return DirectoryPage(
      items: found.skip((page - 1) * pageSize).take(pageSize).toList(),
      page: page,
      totalPages: (found.length / pageSize).ceil(),
    );
  }

  @override
  Future<DirectoryGym> getGym(String gymId) async {
    await Future<void>.delayed(latency);
    return gyms.firstWhere(
      (gym) => gym.gymId == gymId,
      orElse: () => throw const DirectoryGymNotFoundException(),
    );
  }

  /// A copy of the server's lists (`DirectoryCatalog.cs`). The app itself reads
  /// them from the options route; only this fake holds them.
  static const sampleOptions = DirectoryOptions(
    cities: [
      DirectoryOption(code: 'Beirut', nameEn: 'Beirut', nameAr: 'بيروت'),
      DirectoryOption(code: 'Tripoli', nameEn: 'Tripoli', nameAr: 'طرابلس'),
      DirectoryOption(code: 'Sidon', nameEn: 'Sidon', nameAr: 'صيدا'),
      DirectoryOption(code: 'Tyre', nameEn: 'Tyre', nameAr: 'صور'),
      DirectoryOption(code: 'Jounieh', nameEn: 'Jounieh', nameAr: 'جونية'),
      DirectoryOption(code: 'Byblos', nameEn: 'Byblos', nameAr: 'جبيل'),
      DirectoryOption(code: 'Zahle', nameEn: 'Zahle', nameAr: 'زحلة'),
      DirectoryOption(code: 'Baalbek', nameEn: 'Baalbek', nameAr: 'بعلبك'),
      DirectoryOption(code: 'Nabatieh', nameEn: 'Nabatieh', nameAr: 'النبطية'),
      DirectoryOption(code: 'Aley', nameEn: 'Aley', nameAr: 'عاليه'),
    ],
    amenities: [
      DirectoryOption(
        code: 'Parking',
        nameEn: 'Parking',
        nameAr: 'موقف سيارات',
      ),
      DirectoryOption(
        code: 'Showers',
        nameEn: 'Showers',
        nameAr: 'حمّامات للاستحمام',
      ),
      DirectoryOption(code: 'Lockers', nameEn: 'Lockers', nameAr: 'خزائن'),
      DirectoryOption(code: 'Pool', nameEn: 'Pool', nameAr: 'مسبح'),
      DirectoryOption(code: 'Sauna', nameEn: 'Sauna', nameAr: 'ساونا'),
      DirectoryOption(
        code: 'SteamRoom',
        nameEn: 'Steam room',
        nameAr: 'غرفة بخار',
      ),
      DirectoryOption(code: 'Cafe', nameEn: 'Cafe', nameAr: 'مقهى'),
      DirectoryOption(code: 'Wifi', nameEn: 'Wi-Fi', nameAr: 'واي فاي'),
      DirectoryOption(
        code: 'WomenOnlyArea',
        nameEn: 'Women-only area',
        nameAr: 'قسم خاص بالسيدات',
      ),
    ],
  );

  static const sampleGyms = [
    DirectoryGym(
      gymId: 'd1',
      name: 'Demo Gym',
      city: 'Beirut',
      area: 'Hamra',
      description: 'A demo gym with a pool and long opening hours.',
      address: '1 Example Street',
      latitude: 33.8959,
      longitude: 35.4784,
      openingHours: [
        OpeningRange(
          weekday: DateTime.monday,
          opensAt: '06:00',
          closesAt: '22:00',
        ),
        OpeningRange(
          weekday: DateTime.tuesday,
          opensAt: '06:00',
          closesAt: '22:00',
        ),
        OpeningRange(
          weekday: DateTime.wednesday,
          opensAt: '06:00',
          closesAt: '22:00',
        ),
        OpeningRange(
          weekday: DateTime.thursday,
          opensAt: '06:00',
          closesAt: '22:00',
        ),
        OpeningRange(
          weekday: DateTime.friday,
          opensAt: '06:00',
          closesAt: '12:00',
        ),
        OpeningRange(
          weekday: DateTime.friday,
          opensAt: '15:00',
          closesAt: '22:00',
        ),
        OpeningRange(
          weekday: DateTime.saturday,
          opensAt: '00:00',
          closesAt: '23:59',
        ),
      ],
      amenities: ['Parking', 'Showers', 'Pool', 'Wifi'],
      phone: '+961 1 000 000',
    ),
    DirectoryGym(
      gymId: 'd2',
      name: 'Demo Studio',
      city: 'Jounieh',
      address: '2 Example Street',
      latitude: 33.9808,
      longitude: 35.6178,
    ),
    DirectoryGym(
      gymId: 'd3',
      name: 'Demo Women Fitness',
      city: 'Tripoli',
      area: 'El Mina',
      description: 'A demo gym with a women-only area.',
      address: '3 Example Street',
      latitude: 34.4488,
      longitude: 35.8134,
      amenities: ['WomenOnlyArea', 'Lockers', 'Cafe'],
    ),
  ];
}
