// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'member_points_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MemberPointsDto _$MemberPointsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'balance',
      'lifetimePoints',
      'levelName',
      'transactions',
    ],
    disallowNullValues: const [
      'balance',
      'lifetimePoints',
      'levelName',
      'transactions',
    ],
  );
  return MemberPointsDto(
    balance: MemberPointsDto._read_balance(json['balance']),
    lifetimePoints: MemberPointsDto._read_lifetimePoints(
      json['lifetimePoints'],
    ),
    levelName: json['levelName'] as String,
    transactions: CursorPageOfPointTransactionDto.fromJson(
      json['transactions'] as Map<String, dynamic>,
    ),
    additionalProperties:
        MemberPointsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MemberPointsDto._readExtras(
            MemberPointsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MemberPointsDtoToJson(MemberPointsDto instance) =>
    <String, dynamic>{
      'balance': ?MemberPointsDto._write_balance(instance.balance),
      'lifetimePoints': ?MemberPointsDto._write_lifetimePoints(
        instance.lifetimePoints,
      ),
      'levelName': instance.levelName,
      'transactions': instance.transactions.toJson(),
    };
