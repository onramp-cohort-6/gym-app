import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/app.dart';

void main() {
  // Draw behind the Android status and navigation bars, as Android 15 and later
  // always do, so every version looks the same. Widgets keep their content out
  // of the system bars with SafeArea or the padding the Scaffold already gives.
  WidgetsFlutterBinding.ensureInitialized();
  SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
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
