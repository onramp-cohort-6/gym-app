import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        DayOfWeek,
        DayOfWeekKnown,
        DayOfWeekUnknown,
        DayOfWeekValue,
        DirectoryGymDto,
        DirectoryGymRowDto,
        DirectoryOptionDto,
        DirectoryOptionsDto,
        GymOpeningHoursDto,
        PagedResponseOfDirectoryGymRowDto;

/// The public gym directory (M1 discovery). The routes are anonymous, so these
/// calls never carry a token: a signed-out person, an expired session or a
/// renewal that cannot be sent makes no difference to them, and they never
/// refresh or end a session. Every method throws [ApiException] on failure; the
/// server allows 60 requests a minute per address (429).
class DirectoryApi {
  DirectoryApi(this._gym);

  final M1IdentityAndGymsClient _gym;

  /// The fixed cities and amenities.
  Future<DirectoryOptionsDto> options() => guard(
    () async => requirePayload((await _gym.directoryGetOptions()).payload),
  );

  /// One page of listed gyms, ordered by name. [page] starts at 1.
  Future<PagedResponseOfDirectoryGymRowDto> gyms({
    required int page,
    required int pageSize,
    String? search,
    String? city,
    String? area,
  }) => guard(
    () async => requirePayload(
      (await _gym.directoryListGyms(
        page: page,
        pageSize: pageSize,
        search: search,
        city: city,
        area: area,
      )).payload,
    ),
  );

  /// One listed gym. 404 `Directory.GymNotFound`.
  Future<DirectoryGymDto> gym(String gymId) => guard(
    () async =>
        requirePayload((await _gym.directoryGetGym(gymId: gymId)).payload),
  );
}

final directoryApiProvider = Provider<DirectoryApi>(
  (ref) =>
      DirectoryApi(GymApi(ref.watch(anonymousDioProvider)).m1IdentityAndGyms),
);
