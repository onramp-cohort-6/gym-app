/// Date of birth is optional; when given it is a real past date as DDMMYYYY.
bool isValidDateOfBirth(String value, {DateTime? today}) {
  if (!RegExp(r'^\d{8}$').hasMatch(value)) return false;
  final day = int.parse(value.substring(0, 2));
  final month = int.parse(value.substring(2, 4));
  final year = int.parse(value.substring(4));
  final date = DateTime(year, month, day);
  final valid = date.year == year && date.month == month && date.day == day;
  return valid && year > 1900 && date.isBefore(today ?? DateTime.now());
}
