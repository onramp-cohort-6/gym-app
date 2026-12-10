import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/app.dart';

void main() {
  LicenseRegistry.addLicense(_fontLicenses);
  runApp(const ProviderScope(child: GymhiveApp()));
}

Stream<LicenseEntry> _fontLicenses() async* {
  for (final (font, file) in const [
    ('Barlow Condensed', 'OFL-BarlowCondensed.txt'),
    ('IBM Plex Sans Arabic', 'OFL-IBMPlexSansArabic.txt'),
    ('Inter', 'OFL-Inter.txt'),
  ]) {
    final text = await rootBundle.loadString('assets/fonts/$file');
    yield LicenseEntryWithLineBreaks([font], text);
  }
}
