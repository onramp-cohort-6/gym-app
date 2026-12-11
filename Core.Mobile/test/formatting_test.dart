import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:intl/intl.dart';

/// The app shows Western digits (0-9) in English and in Arabic.
void main() {
  setUpAll(initializeDateFormatting);

  test('Arabic formats numbers and dates with Western digits', () {
    expect(NumberFormat.decimalPattern('ar').format(12345), '12,345');
    expect(
      DateFormat.yMd('ar').format(DateTime(2026, 12, 10)),
      contains('2026'),
    );
  });
}
