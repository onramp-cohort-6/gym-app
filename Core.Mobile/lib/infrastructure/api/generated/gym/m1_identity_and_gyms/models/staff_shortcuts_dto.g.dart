// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'staff_shortcuts_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StaffShortcutsDto _$StaffShortcutsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'pendingBookings',
      'openReservations',
      'todaysCheckIns',
      'pendingJoinRequests',
    ],
  );
  return StaffShortcutsDto(
    pendingBookings: StaffShortcutsDto._read_pendingBookings(
      json['pendingBookings'],
    ),
    openReservations: StaffShortcutsDto._read_openReservations(
      json['openReservations'],
    ),
    todaysCheckIns: StaffShortcutsDto._read_todaysCheckIns(
      json['todaysCheckIns'],
    ),
    pendingJoinRequests: StaffShortcutsDto._read_pendingJoinRequests(
      json['pendingJoinRequests'],
    ),
    additionalProperties:
        StaffShortcutsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StaffShortcutsDto._readExtras(
            StaffShortcutsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StaffShortcutsDtoToJson(StaffShortcutsDto instance) =>
    <String, dynamic>{
      'pendingBookings': StaffShortcutsDto._write_pendingBookings(
        instance.pendingBookings,
      ),
      'openReservations': StaffShortcutsDto._write_openReservations(
        instance.openReservations,
      ),
      'todaysCheckIns': StaffShortcutsDto._write_todaysCheckIns(
        instance.todaysCheckIns,
      ),
      'pendingJoinRequests': StaffShortcutsDto._write_pendingJoinRequests(
        instance.pendingJoinRequests,
      ),
    };
