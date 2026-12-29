// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_blocked_person_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfBlockedPersonDto _$PagedResponseOfBlockedPersonDtoFromJson(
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
  return PagedResponseOfBlockedPersonDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => BlockedPersonDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfBlockedPersonDto._read_page(json['page']),
    pageSize: PagedResponseOfBlockedPersonDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfBlockedPersonDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfBlockedPersonDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfBlockedPersonDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfBlockedPersonDto._readExtras(
            PagedResponseOfBlockedPersonDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfBlockedPersonDtoToJson(
  PagedResponseOfBlockedPersonDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfBlockedPersonDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfBlockedPersonDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfBlockedPersonDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfBlockedPersonDto._write_totalPages(
    instance.totalPages,
  ),
};
