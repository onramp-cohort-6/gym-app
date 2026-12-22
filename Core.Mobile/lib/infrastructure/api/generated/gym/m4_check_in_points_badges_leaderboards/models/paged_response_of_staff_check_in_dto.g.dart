// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_staff_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfStaffCheckInDto _$PagedResponseOfStaffCheckInDtoFromJson(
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
  return PagedResponseOfStaffCheckInDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StaffCheckInDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfStaffCheckInDto._read_page(json['page']),
    pageSize: PagedResponseOfStaffCheckInDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfStaffCheckInDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfStaffCheckInDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfStaffCheckInDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfStaffCheckInDto._readExtras(
            PagedResponseOfStaffCheckInDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfStaffCheckInDtoToJson(
  PagedResponseOfStaffCheckInDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfStaffCheckInDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfStaffCheckInDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfStaffCheckInDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfStaffCheckInDto._write_totalPages(
    instance.totalPages,
  ),
};
