// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_staff_reservation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfStaffReservationDto _$PagedResponseOfStaffReservationDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'items',
      'page',
      'pageSize',
      'totalCount',
      'totalPages',
    ],
    disallowNullValues: const [
      'items',
      'page',
      'pageSize',
      'totalCount',
      'totalPages',
    ],
  );
  return PagedResponseOfStaffReservationDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StaffReservationDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfStaffReservationDto._read_page(json['page']),
    pageSize: PagedResponseOfStaffReservationDto._read_pageSize(
      json['pageSize'],
    ),
    totalCount: PagedResponseOfStaffReservationDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfStaffReservationDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfStaffReservationDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : PagedResponseOfStaffReservationDto._readExtras(
            PagedResponseOfStaffReservationDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfStaffReservationDtoToJson(
  PagedResponseOfStaffReservationDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfStaffReservationDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfStaffReservationDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfStaffReservationDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfStaffReservationDto._write_totalPages(
    instance.totalPages,
  ),
};
