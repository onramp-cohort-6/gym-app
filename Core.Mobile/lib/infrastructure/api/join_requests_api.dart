import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart'
    show parseApiTimestamp;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show JoinRequestSource, MyJoinRequestDto;

/// The member's own join requests (M1 discovery). Every method throws
/// [ApiException] on failure.
class JoinRequestsApi {
  JoinRequestsApi(this._gym);

  final M1IdentityAndGymsClient _gym;

  /// Asks to join a listed gym. A gym already waited for answers that request.
  Future<MyJoinRequestDto> send(String gymId) => guard(
    () async => requirePayload(
      (await _gym.myJoinRequestsSend(
        body: SendJoinRequestRequest(gymId: gymId),
      )).payload,
    ),
  );

  /// The waiting requests, from the directory and from a code, newest first.
  Future<List<MyJoinRequestDto>> mine() => guard(
    () async =>
        requirePayload((await _gym.myJoinRequestsGetMine()).payload).items,
  );

  Future<void> cancel(String id) async {
    await guard(() => _gym.myJoinRequestsCancel(id: id));
  }
}

final joinRequestsApiProvider = Provider<JoinRequestsApi>(
  (ref) => JoinRequestsApi(ref.watch(gymApiProvider).m1IdentityAndGyms),
);
