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

/// One list of partner requests and how far it has been read.
class PartnerRequests {
  const PartnerRequests({
    required this.items,
    this.nextCursor,
    this.isLoadingMore = false,
    this.busyIds = const {},
  });

  final List<PartnerRequestDto> items;
  final String? nextCursor;
  final bool isLoadingMore;

  /// Requests with an action on the way.
  final Set<String> busyIds;

  PartnerRequests copyWith({
    List<PartnerRequestDto>? items,
    String? Function()? nextCursor,
    bool? isLoadingMore,
    Set<String>? busyIds,
  }) => PartnerRequests(
    items: items ?? this.items,
    nextCursor: nextCursor == null ? this.nextCursor : nextCursor(),
    isLoadingMore: isLoadingMore ?? this.isLoadingMore,
    busyIds: busyIds ?? this.busyIds,
  );
}

/// How accept, decline or cancel ended. [gone] means someone else already
/// answered it or it expired; [ignored] that one was already running.
enum RequestActionResult { done, gone, failed, ignored }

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

/// The member's partnerships, and the one being ended.
class Partnerships {
  const Partnerships({required this.items, this.endingId});

  final List<PartnershipDto> items;
  final String? endingId;
}
