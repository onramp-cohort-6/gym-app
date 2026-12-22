// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_gym_member_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfGymMemberRowDto _$PagedResponseOfGymMemberRowDtoFromJson(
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
  return PagedResponseOfGymMemberRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => GymMemberRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfGymMemberRowDto._read_page(json['page']),
    pageSize: PagedResponseOfGymMemberRowDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfGymMemberRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfGymMemberRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfGymMemberRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfGymMemberRowDto._readExtras(
            PagedResponseOfGymMemberRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfGymMemberRowDtoToJson(
  PagedResponseOfGymMemberRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfGymMemberRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfGymMemberRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfGymMemberRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfGymMemberRowDto._write_totalPages(
    instance.totalPages,
  ),
};
