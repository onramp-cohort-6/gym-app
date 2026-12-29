// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_directory_gym_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfDirectoryGymRowDto _$PagedResponseOfDirectoryGymRowDtoFromJson(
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
  return PagedResponseOfDirectoryGymRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => DirectoryGymRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfDirectoryGymRowDto._read_page(json['page']),
    pageSize: PagedResponseOfDirectoryGymRowDto._read_pageSize(
      json['pageSize'],
    ),
    totalCount: PagedResponseOfDirectoryGymRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfDirectoryGymRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfDirectoryGymRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : PagedResponseOfDirectoryGymRowDto._readExtras(
            PagedResponseOfDirectoryGymRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfDirectoryGymRowDtoToJson(
  PagedResponseOfDirectoryGymRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfDirectoryGymRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfDirectoryGymRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfDirectoryGymRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfDirectoryGymRowDto._write_totalPages(
    instance.totalPages,
  ),
};
