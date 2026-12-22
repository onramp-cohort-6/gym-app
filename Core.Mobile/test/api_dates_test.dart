import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';

void main() {
  group('timestamps', () {
    test('read ddMMyyyy HH:mm:ss as UTC', () {
      final value = parseApiTimestamp('20122026 19:30:05');

      expect(value, DateTime.utc(2026, 12, 20, 19, 30, 5));
      expect(value.isUtc, isTrue);
    });

    test('refuse ISO 8601 and other shapes', () {
      for (final text in [
        '2026-12-20T19:30:05Z',
        '20122026',
        '20122026 19:30',
        '2012202619:30:05',
        '',
      ]) {
        expect(
          () => parseApiTimestamp(text),
          throwsFormatException,
          reason: text,
        );
      }
    });

    test('refuse impossible dates and times', () {
      for (final text in [
        '31022026 10:00:00',
        '00012026 10:00:00',
        '01132026 10:00:00',
        '01012026 24:00:00',
        '01012026 10:60:00',
      ]) {
        expect(
          () => parseApiTimestamp(text),
          throwsFormatException,
          reason: text,
        );
      }
    });

    test('an optional field may be null', () {
      expect(parseApiTimestampOrNull(null), isNull);
      expect(parseApiTimestampOrNull('01012026 00:00:00'), DateTime.utc(2026));
    });

    test('are written in UTC and read back unchanged', () {
      final local = DateTime(2026, 3, 9, 7, 5, 1);
      final text = formatApiTimestamp(local);

      expect(text, matches(RegExp(r'^\d{8} \d{2}:\d{2}:\d{2}$')));
      expect(parseApiTimestamp(text), local.toUtc());
      expect(
        formatApiTimestamp(DateTime.utc(2026, 3, 9, 7, 5, 1)),
        '09032026 07:05:01',
      );
    });
  });

  group('gym-local values', () {
    test('a date reads and writes ddMMyyyy without a time zone', () {
      final date = GymDate.parse('05012027');

      expect(date, const GymDate(2027, 1, 5));
      expect(date.toWire(), '05012027');
      expect(() => GymDate.parse('29022027'), throwsFormatException);
      expect(() => GymDate.parse('2027-01-05'), throwsFormatException);
    });

    test('dates order by day', () {
      expect(
        const GymDate(2026, 12, 31).compareTo(const GymDate(2027, 1, 1)),
        isNegative,
      );
    });

    test('a time reads and writes HH:mm', () {
      expect(GymTime.parse('06:30'), const GymTime(6, 30));
      expect(const GymTime(6, 5).toWire(), '06:05');
      for (final text in ['24:00', '6:30', '06:60', '06:30:00']) {
        expect(() => GymTime.parse(text), throwsFormatException, reason: text);
      }
      expect(
        GymTime.parse('23:59').compareTo(GymTime.parse('00:00')),
        isPositive,
      );
    });
  });
}
