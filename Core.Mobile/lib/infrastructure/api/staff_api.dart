import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show StaffShortcutsDto;

/// The staff shortcuts of the member app (M1, F05). Every method throws [ApiException] on failure.
class StaffApi {
  StaffApi(this._client);

  final M1IdentityAndGymsClient _client;

  /// What waits for staff in the session gym. A count is null without its permission; 403 for a caller with
  /// none of `bookings.manage`, `shop.fulfil` and `checkin.manage`.
  Future<StaffShortcutsDto> shortcuts() => guard(
    () async => requirePayload((await _client.staffShortcutsGet()).payload),
  );
}

final staffApiProvider = Provider<StaffApi>(
  (ref) => StaffApi(ref.watch(gymApiProvider).m1IdentityAndGyms),
);
