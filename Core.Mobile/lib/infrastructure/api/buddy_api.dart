import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show BuddySuggestionDto, ExperienceLevel, PreferredTimeSlot;

/// Training buddy suggestions (M11). Every method throws [ApiException] on
/// failure.
class BuddyApi {
  BuddyApi(this._client);

  final M11AiClient _client;

  Future<List<BuddySuggestionDto>> suggestions() => guard(
    () async =>
        requirePayload((await _client.buddySuggestionsGet()).payload).items,
  );

  /// The member does not want to see this suggestion again. 404
  /// `Buddy.NotFound`.
  Future<void> dismiss(String id) async {
    await guard(() => _client.buddySuggestionsDismiss(id: id));
  }
}

final buddyApiProvider = Provider<BuddyApi>(
  (ref) => BuddyApi(ref.watch(gymApiProvider).m11Ai),
);
