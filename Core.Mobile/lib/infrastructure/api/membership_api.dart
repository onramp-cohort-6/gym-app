import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart' show GymDate;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        DueDto,
        DueStatus,
        MyMembershipDto,
        ReceiptSummaryDto,
        SubscriptionDto,
        SubscriptionStatus;

/// The member's own plan, dues and receipts (M2). Every method throws
/// [ApiException] on failure. Payments are recorded by staff in the dashboard.
///
/// Serves #95 (membership overview).
class MembershipApi {
  MembershipApi(this._client);

  final M2MembershipsAndAccountingClient _client;

  /// The current subscription, the open dues and the recent receipts.
  Future<MyMembershipDto> mine() => guard(
    () async => requirePayload((await _client.myMembershipGet()).payload),
  );
}

final membershipApiProvider = Provider<MembershipApi>(
  (ref) => MembershipApi(ref.watch(gymApiProvider).m2MembershipsAndAccounting),
);

/// First and last day of the subscription, on the gym's calendar.
extension SubscriptionDates on SubscriptionDto {
  GymDate get startsOnDate => GymDate.parse(startsOn);

  GymDate get expiresOnDate => GymDate.parse(expiresOn);
}

/// The day the due must be paid, on the gym's calendar.
extension DueDates on DueDto {
  GymDate get dueOnDate => GymDate.parse(dueOn);
}

/// When the payment was recorded, as a UTC [DateTime].
extension ReceiptDates on ReceiptSummaryDto {
  DateTime get paidAtUtc => parseApiTimestamp(paidAt);
}
