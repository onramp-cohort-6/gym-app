import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The join calls the screens need. The app uses [RealJoinGymRepository]; the fake lives in the tests.
abstract interface class JoinGymRepository {
  /// Looks the code up and writes nothing. Throws [JoinException] for a wrong or inactive code, a gym the member
  /// already belongs to, too many tries or no connection.
  Future<GymPreview> preview(String code);

  /// Joins with the code. [JoinOutcome.pendingApproval] when staff must approve; an active join also moves the
  /// session to the gym.
  Future<JoinResult> join(String code);

  /// Moves the session to a gym the member joined but could not open. Throws [JoinException].
  Future<void> openGym(String gymId);

  /// What staff decided about the pending request so far.
  Future<RequestStatus> requestStatus();
}

/// `POST /gyms/join/preview`, then `POST /gyms/join`, then `POST /auth/switch-workspace` for an active join.
class RealJoinGymRepository implements JoinGymRepository {
  RealJoinGymRepository(this._gyms, this._sessions);

  final GymsApi _gyms;
  final SessionApi _sessions;

  @override
  Future<GymPreview> preview(String code) async {
    final trimmed = code.trim();
    try {
      final dto = await _gyms.preview(trimmed);
      return GymPreview(
        code: trimmed,
        name: dto.gymName,
        logoUrl: dto.logoUrl,
        address: dto.address,
        description: dto.description,
        requiresApproval: dto.requiresApproval,
      );
    } on ApiException catch (error) {
      throw JoinException(_failure(error));
    }
  }

  @override
  Future<JoinResult> join(String code) async {
    final JoinAnswer answer;
    try {
      answer = await _gyms.join(code.trim());
    } on ApiException catch (error) {
      throw JoinException(_failure(error));
    }
    if (answer.pending) {
      return JoinResult(
        gymId: answer.gymId,
        outcome: JoinOutcome.pendingApproval,
      );
    }
    var opened = true;
    try {
      await _sessions.switchTo(answer.gymId);
    } on ApiException {
      // The member is in the gym now; the page offers to open it again.
      opened = false;
    }
    return JoinResult(
      gymId: answer.gymId,
      outcome: JoinOutcome.joined,
      opened: opened,
    );
  }

  @override
  Future<void> openGym(String gymId) async {
    try {
      await _sessions.switchTo(gymId);
    } on ApiException {
      throw const JoinException(JoinFailure.notOpened);
    }
  }

  /// Waits for #268: the gym list has no membership status yet, so there is nothing to ask. The member keeps
  /// waiting; the call makes no request.
  @override
  Future<RequestStatus> requestStatus() async => RequestStatus.pending;

  JoinFailure _failure(ApiException error) {
    if (error.kind == ApiFailureKind.network) return JoinFailure.network;
    if (error.code == 'Gym.InvalidJoinCode') return JoinFailure.invalidCode;
    if (error.code == 'Gym.AlreadyMember') return JoinFailure.alreadyMember;
    if (error.code == 'Gym.JoinNotAllowed') return JoinFailure.notAllowed;
    if (error.status == 429) return JoinFailure.tooManyTries;
    return JoinFailure.failed;
  }
}
