// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_dashboard_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymDashboardDto _$GymDashboardDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'membersToday',
      'checkInsToday',
      'bookingsToday',
      'overdueDues',
      'openReports',
      'comebackReturned',
      'comebackTracking',
    ],
    disallowNullValues: const [
      'membersToday',
      'checkInsToday',
      'bookingsToday',
      'overdueDues',
      'openReports',
      'comebackReturned',
      'comebackTracking',
    ],
  );
  return GymDashboardDto(
    membersToday: GymDashboardDto._read_membersToday(json['membersToday']),
    checkInsToday: GymDashboardDto._read_checkInsToday(json['checkInsToday']),
    bookingsToday: GymDashboardDto._read_bookingsToday(json['bookingsToday']),
    overdueDues: GymDashboardDto._read_overdueDues(json['overdueDues']),
    openReports: GymDashboardDto._read_openReports(json['openReports']),
    comebackReturned: GymDashboardDto._read_comebackReturned(
      json['comebackReturned'],
    ),
    comebackTracking: GymDashboardDto._read_comebackTracking(
      json['comebackTracking'],
    ),
    additionalProperties:
        GymDashboardDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymDashboardDto._readExtras(
            GymDashboardDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymDashboardDtoToJson(
  GymDashboardDto instance,
) => <String, dynamic>{
  'membersToday': ?GymDashboardDto._write_membersToday(instance.membersToday),
  'checkInsToday': ?GymDashboardDto._write_checkInsToday(
    instance.checkInsToday,
  ),
  'bookingsToday': ?GymDashboardDto._write_bookingsToday(
    instance.bookingsToday,
  ),
  'overdueDues': ?GymDashboardDto._write_overdueDues(instance.overdueDues),
  'openReports': ?GymDashboardDto._write_openReports(instance.openReports),
  'comebackReturned': ?GymDashboardDto._write_comebackReturned(
    instance.comebackReturned,
  ),
  'comebackTracking': ?GymDashboardDto._write_comebackTracking(
    instance.comebackTracking,
  ),
};
