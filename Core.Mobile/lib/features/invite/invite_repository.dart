import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The call the screen needs: `GET /me/invite-code`.
abstract interface class InviteRepository {
  /// The member's code, or null when this gym does not offer invites.
  Future<InviteCode?> myCode();
}

/// The member's code over the API. It is the personal member code, made on
/// first use; it is not the gym's join code. A gym that is not a gym (404)
/// has no invites.
class RealInviteRepository implements InviteRepository {
  RealInviteRepository(this._gyms);

  final GymsApi _gyms;

  @override
  Future<InviteCode?> myCode() async {
    try {
      final code = await _gyms.inviteCode();
      final gyms = await _gyms.myGyms();
      final current = gyms.where((g) => g.isCurrent).firstOrNull;
      return InviteCode(
        code: code,
        gymName: current?.displayName ?? current?.workspaceName ?? '',
      );
    } on ApiException catch (error) {
      if (error.status == 404) return null;
      rethrow;
    }
  }
}
