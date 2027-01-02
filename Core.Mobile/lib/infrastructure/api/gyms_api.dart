import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';
import 'package:gymhive/infrastructure/api/generated/platform/platform_api.dart'
    as platform;

export 'package:gymhive/infrastructure/api/core/api_dates.dart'
    show GymDate, GymTime;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        DayOfWeek,
        DayOfWeekKnown,
        DayOfWeekUnknown,
        DayOfWeekValue,
        EarnedBadgeDto,
        ExperienceLevel,
        ExperienceLevelKnown,
        ExperienceLevelUnknown,
        ExperienceLevelValue,
        Gender,
        GymMemberStatus,
        GymMemberStatusKnown,
        GymMemberStatusUnknown,
        GymMemberStatusValue,
        JoinCodeKind,
        JoinCodeKindKnown,
        JoinCodeKindUnknown,
        JoinCodeKindValue,
        JoinGymResult,
        JoinPreviewDto,
        LeaveGymDto,
        LevelDto,
        MemberProfileDto,
        MyProfileDto,
        PreferencesDto,
        PreferredTimeSlot;
export 'package:gymhive/infrastructure/api/generated/platform/exports.dart'
    show WorkspaceMembershipResponse;

/// What `POST /gyms/join` answered: the gym and whether staff still have to approve the member.
class JoinAnswer {
  const JoinAnswer({required this.gymId, required this.pending});

  final String gymId;
  final bool pending;
}

/// One gym of the member and whether staff have not approved the join yet.
class MyGymEntry {
  const MyGymEntry({required this.gym, required this.pending});

  final platform.WorkspaceMembershipResponse gym;
  final bool pending;
}

/// The member's gyms and gym profile (M1). Every method throws [ApiException] on failure.
///
/// Serves:
/// - `JoinGymRepository` (#505): `preview` is [preview] (the gym shown before joining) and `join` is [join].
///   `requestStatus` has no route yet.
/// - `GymSwitcherRepository.myGyms` (#72) through [myGyms] (`GET /auth/my-workspaces`). Every row has a
///   `membershipStatus`: a gym whose request still waits is `Pending` ([MyGymRow.isPendingApproval], #268) and
///   cannot be entered. [myGymEntries] reads the same field from the raw answer, so it also works with a server
///   from before #539.
/// - `LeaveGymRepository.leave` (#82) through [leave]. It always leaves the SESSION gym; the next gym comes from
///   [myGyms] afterwards. `currentGym` is a row of [myGyms].
/// - `InviteRepository.myCode` (#83) through [inviteCode].
/// - `ProfileRepository` (#73): [profile], [updateProfile], [updatePreferences].
///
/// Staff routes of M1 (members, join requests, settings, dashboard) are the dashboard's and are not offered.
class GymsApi {
  GymsApi(this._gym, this._platform, this._dio);

  final M1IdentityAndGymsClient _gym;
  final platform.PlatformClient _platform;
  final Dio _dio;

  /// The gym behind a gym code or a member invite code, before joining. 404 `Gym.InvalidJoinCode`,
  /// 409 `Gym.AlreadyMember`.
  Future<JoinPreviewDto> preview(String code) => guard(
    () async => requirePayload(
      (await _gym.gymJoinPreviewPreview(body: JoinPreviewRequest(code: code)))
          .payload,
    ),
  );

  /// Joins with a gym code (`POST /gyms/join`), after the member confirmed the preview. 404 `Gym.InvalidJoinCode`, 409
  /// `Gym.AlreadyMember`, 403 `Gym.JoinNotAllowed`, 429 after 5 tries in a minute.
  ///
  /// Read by hand, not through the generated client, so it works with both answers of the route: a bare gym id
  /// (before join approval, #267) and `{ gymId, status }` (after it). A bare id means the member is in.
  Future<JoinAnswer> join(String code) => guard(() async {
    final response = await _dio.post<Object?>(
      '/api/v1/Gyms/join',
      data: {'code': code},
    );
    final body = response.data;
    final payload = body is Map ? body['payload'] : null;
    if (payload is String && payload.isNotEmpty) {
      return JoinAnswer(gymId: payload, pending: false);
    }
    if (payload is Map) {
      final gymId = payload['gymId'];
      final status = payload['status'];
      if (gymId is String && gymId.isNotEmpty && status is String) {
        switch (status.toLowerCase()) {
          case 'pending':
            return JoinAnswer(gymId: gymId, pending: true);
          case 'active':
            return JoinAnswer(gymId: gymId, pending: false);
        }
      }
    }
    throw const ApiException(kind: ApiFailureKind.unreadable);
  });

  /// Every gym the member belongs to or waits to join, the session gym marked `isCurrent`. A gym whose request
  /// is still Pending is listed too; it cannot be entered.
  Future<List<platform.WorkspaceMembershipResponse>> myGyms() => guard(
    () async => requirePayload((await _platform.authGetMyWorkspaces()).payload),
  );

  /// [myGyms] with the membership status of each gym.
  ///
  /// Read by hand, not through the generated client, so it works before and after the answer types
  /// `membershipStatus` (#539): the field is read from the raw JSON either way. A row without it is an
  /// active membership.
  Future<List<MyGymEntry>> myGymEntries() => guard(() async {
    final response = await _dio.get<Object?>('/api/v1/Auth/my-workspaces');
    final body = response.data;
    final payload = body is Map ? body['payload'] : null;
    if (payload is! List) {
      throw const ApiException(kind: ApiFailureKind.unreadable);
    }
    try {
      return [
        for (final row in payload)
          if (row is Map)
            MyGymEntry(
              // A row without a status is an active membership, whether or not the model requires one (#539).
              gym: platform.WorkspaceMembershipResponse.fromJson({
                'membershipStatus': 'Active',
                ...row.cast<String, Object?>(),
              }),
              pending: '${row['membershipStatus']}'.toLowerCase() == 'pending',
            ),
      ];
    } on Object {
      throw const ApiException(kind: ApiFailureKind.unreadable);
    }
  });

  /// Leaves the session gym. [hideMyContent] hides the member's posts, comments and chat messages. 409
  /// `Workspace.SoleAdmin` for the gym's only admin.
  Future<LeaveGymDto> leave({required bool hideMyContent}) => guard(
    () async => requirePayload(
      (await _gym.gymMembershipLeave(
        body: LeaveGymRequest(hideMyContent: hideMyContent),
      )).payload,
    ),
  );

  /// What another member of the session gym shows. 404 `Member.NotFound`.
  Future<MemberProfileDto> memberProfile(String userId) => guard(
    () async =>
        requirePayload((await _gym.memberProfileGet(userId: userId)).payload),
  );

  /// The member's personal invite code in the session gym, made on first use.
  Future<String> inviteCode() => guard(
    () async =>
        requirePayload((await _gym.myProfileGetInviteCode()).payload)
            .inviteCode,
  );

  /// The member's profile in the session gym.
  Future<MyProfileDto> profile() => guard(
    () async => requirePayload((await _gym.myProfileGetProfile()).payload),
  );

  /// Replaces the profile. A null optional field clears it. Answers the updated profile.
  Future<MyProfileDto> updateProfile({
    required String firstName,
    required String lastName,
    String? bio,
    String? goals,
    ExperienceLevel? experienceLevel,
    List<PreferredTimeSlot>? preferredTimes,
    GymDate? dateOfBirth,
    Gender? gender,
  }) => guard(
    () async => requirePayload(
      (await _gym.myProfileUpdateProfile(
        body: UpdateMyProfileRequest(
          firstName: firstName,
          lastName: lastName,
          bio: bio,
          goals: goals,
          experienceLevel: experienceLevel,
          preferredTimes: preferredTimes,
          dateOfBirth: dateOfBirth?.toWire(),
          gender: gender,
        ),
      )).payload,
    ),
  );

  /// Changes the switches given; an omitted (null) one stays unchanged. Answers all four values.
  Future<PreferencesDto> updatePreferences({
    bool? lookingForPartner,
    bool? showOnLeaderboard,
    bool? pushEnabled,
    bool? inAppEnabled,
  }) => guard(
    () async => requirePayload(
      (await _gym.myProfileUpdatePreferences(
        body: UpdatePreferencesRequest(
          lookingForPartner: lookingForPartner,
          showOnLeaderboard: showOnLeaderboard,
          pushEnabled: pushEnabled,
          inAppEnabled: inAppEnabled,
        ),
      )).payload,
    ),
  );
}

final gymsApiProvider = Provider<GymsApi>(
  (ref) => GymsApi(
    ref.watch(gymApiProvider).m1IdentityAndGyms,
    ref.watch(platformApiProvider).platform,
    ref.watch(dioProvider),
  ),
);

extension LeaveGymDtoDates on LeaveGymDto {
  DateTime get leftAtUtc => parseApiTimestamp(leftAt);
}

extension MyProfileDtoFields on MyProfileDto {
  GymDate? get dateOfBirthDate =>
      dateOfBirth == null ? null : GymDate.parse(dateOfBirth!);
}

extension JoinGymResultStatus on JoinGymResult {
  /// Staff have not approved the join request yet: the gym cannot be entered.
  bool get isPendingApproval => status == GymMemberStatus.pending;
}

extension MyGymRow on platform.WorkspaceMembershipResponse {
  /// Staff have not approved the join request yet: the gym cannot be entered or switched to.
  bool get isPendingApproval =>
      membershipStatus == platform.GymMemberStatus.pending;
}
