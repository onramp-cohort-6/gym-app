// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_member_ref.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfMemberRef _$ListResponseOfMemberRefFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfMemberRef(
    items: (json['items'] as List<dynamic>)
        .map((e) => MemberRef.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfMemberRef._extras(json, 'additionalProperties') == null
        ? const {}
        : ListResponseOfMemberRef._readExtras(
            ListResponseOfMemberRef._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfMemberRefToJson(
  ListResponseOfMemberRef instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
