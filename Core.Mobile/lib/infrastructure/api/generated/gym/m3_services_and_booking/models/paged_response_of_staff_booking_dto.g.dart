// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_staff_booking_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfStaffBookingDto _$PagedResponseOfStaffBookingDtoFromJson(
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
  return PagedResponseOfStaffBookingDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StaffBookingDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfStaffBookingDto._read_page(json['page']),
    pageSize: PagedResponseOfStaffBookingDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfStaffBookingDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfStaffBookingDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfStaffBookingDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfStaffBookingDto._readExtras(
            PagedResponseOfStaffBookingDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfStaffBookingDtoToJson(
  PagedResponseOfStaffBookingDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfStaffBookingDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfStaffBookingDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfStaffBookingDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfStaffBookingDto._write_totalPages(
    instance.totalPages,
  ),
};
