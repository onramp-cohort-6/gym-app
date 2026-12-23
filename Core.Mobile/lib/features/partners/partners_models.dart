import 'package:gymhive/infrastructure/api/partners_api.dart';

/// The time of day the member wants to train. The search route takes one
/// gym-local time, so each choice stands for a typical hour of it.
enum TrainingTime {
  morning(GymTime(8, 0)),
  afternoon(GymTime(14, 0)),
  evening(GymTime(18, 0));

  const TrainingTime(this.time);

  final GymTime time;
}

/// What the member narrows the search by. Null means no limit.
class PartnerFilters {
  const PartnerFilters({this.search = '', this.level, this.time});

  final String search;
  final ExperienceLevel? level;
  final TrainingTime? time;
}

/// The members read so far.
class PartnerResults {
  const PartnerResults({
    required this.members,
    this.nextCursor,
    this.isLoadingMore = false,
  });

  final List<PartnerSearchRowDto> members;

  /// Null on the last page.
  final String? nextCursor;
  final bool isLoadingMore;

  PartnerResults copyWith({bool? isLoadingMore}) => PartnerResults(
    members: members,
    nextCursor: nextCursor,
    isLoadingMore: isLoadingMore ?? this.isLoadingMore,
  );
}

/// Why a request was not sent.
enum SendFailure {
  alreadyPending,
  mustWait,
  alreadyPartners,
  notLooking,
  memberGone,
  offline,
  other,
}

/// The state of one request being sent.
class SendState {
  const SendState({this.isSending = false, this.failure});

  final bool isSending;
  final SendFailure? failure;
}
