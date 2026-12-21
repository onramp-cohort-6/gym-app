// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_results_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackResultsDto _$ComebackResultsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['treatment', 'holdout'],
    disallowNullValues: const ['treatment', 'holdout'],
  );
  return ComebackResultsDto(
    treatment: ComebackGroupResultDto.fromJson(
      json['treatment'] as Map<String, dynamic>,
    ),
    holdout: ComebackGroupResultDto.fromJson(
      json['holdout'] as Map<String, dynamic>,
    ),
    additionalProperties:
        ComebackResultsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackResultsDto._readExtras(
            ComebackResultsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackResultsDtoToJson(ComebackResultsDto instance) =>
    <String, dynamic>{
      'treatment': instance.treatment.toJson(),
      'holdout': instance.holdout.toJson(),
    };
