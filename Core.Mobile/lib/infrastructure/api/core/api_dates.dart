/// Date and time values on the wire (`docs/gym/api-contract.md`, Conventions).
///
/// - A timestamp is UTC, `ddMMyyyy HH:mm:ss`. It becomes a UTC [DateTime]; convert it with `toLocal()` only to
///   show it.
/// - A gym-local date (`ddMMyyyy`) or time of day (`HH:mm`) is the gym's wall clock. It is never a [DateTime]:
///   converting it to UTC or to the phone's time zone would move it. Use [GymDate] and [GymTime].
library;

final _timestamp = RegExp(r'^(\d{2})(\d{2})(\d{4}) (\d{2}):(\d{2}):(\d{2})$');
final _date = RegExp(r'^(\d{2})(\d{2})(\d{4})$');
final _time = RegExp(r'^([01]\d|2[0-3]):([0-5]\d)$');

/// Reads a timestamp (`ddMMyyyy HH:mm:ss`, UTC). Throws a [FormatException] for any other text, including an
/// impossible date such as `31022026 10:00:00`.
DateTime parseApiTimestamp(String value) {
  final match = _timestamp.firstMatch(value);
  if (match == null) {
    throw FormatException('Expected a ddMMyyyy HH:mm:ss timestamp.', value);
  }
  final [day, month, year, hour, minute, second] = [
    for (var group = 1; group <= 6; group++) int.parse(match[group]!),
  ];
  final result = DateTime.utc(year, month, day, hour, minute, second);
  if (result.day != day ||
      result.month != month ||
      hour > 23 ||
      minute > 59 ||
      second > 59) {
    throw FormatException('Not a real date and time.', value);
  }
  return result;
}

/// [parseApiTimestamp] for an optional field.
DateTime? parseApiTimestampOrNull(String? value) =>
    value == null ? null : parseApiTimestamp(value);

/// Writes a timestamp for the API: converted to UTC, `ddMMyyyy HH:mm:ss`.
String formatApiTimestamp(DateTime value) {
  final utc = value.toUtc();
  return '${_two(utc.day)}${_two(utc.month)}${_four(utc.year)} '
      '${_two(utc.hour)}:${_two(utc.minute)}:${_two(utc.second)}';
}

/// A calendar day in the gym's time zone (`ddMMyyyy` on the wire).
class GymDate implements Comparable<GymDate> {
  const GymDate(this.year, this.month, this.day);

  /// Reads `ddMMyyyy`. Throws a [FormatException] for any other text or an impossible date.
  factory GymDate.parse(String value) {
    final match = _date.firstMatch(value);
    if (match == null) {
      throw FormatException('Expected a ddMMyyyy date.', value);
    }
    final day = int.parse(match[1]!);
    final month = int.parse(match[2]!);
    final year = int.parse(match[3]!);
    final check = DateTime.utc(year, month, day);
    if (check.day != day || check.month != month) {
      throw FormatException('Not a real date.', value);
    }
    return GymDate(year, month, day);
  }

  final int year;
  final int month;
  final int day;

  /// `ddMMyyyy`, as the API expects it.
  String toWire() => '${_two(day)}${_two(month)}${_four(year)}';

  @override
  int compareTo(GymDate other) =>
      (year - other.year) * 10000 +
      (month - other.month) * 100 +
      (day - other.day);

  @override
  bool operator ==(Object other) =>
      other is GymDate &&
      other.year == year &&
      other.month == month &&
      other.day == day;

  @override
  int get hashCode => Object.hash(year, month, day);

  @override
  String toString() => toWire();
}

/// A time of day on the gym's wall clock (`HH:mm` on the wire).
class GymTime implements Comparable<GymTime> {
  const GymTime(this.hour, this.minute);

  /// Reads `HH:mm` (00:00 to 23:59). Throws a [FormatException] for any other text.
  factory GymTime.parse(String value) {
    final match = _time.firstMatch(value);
    if (match == null) {
      throw FormatException('Expected an HH:mm time.', value);
    }
    return GymTime(int.parse(match[1]!), int.parse(match[2]!));
  }

  final int hour;
  final int minute;

  /// `HH:mm`, as the API expects it.
  String toWire() => '${_two(hour)}:${_two(minute)}';

  @override
  int compareTo(GymTime other) =>
      (hour - other.hour) * 60 + (minute - other.minute);

  @override
  bool operator ==(Object other) =>
      other is GymTime && other.hour == hour && other.minute == minute;

  @override
  int get hashCode => Object.hash(hour, minute);

  @override
  String toString() => toWire();
}

String _two(int value) => value.toString().padLeft(2, '0');

String _four(int value) => value.toString().padLeft(4, '0');
