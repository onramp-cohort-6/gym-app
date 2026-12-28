import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/push/push_registration.dart';
import 'package:gymhive/app/realtime_connection_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

class GymhiveApp extends ConsumerWidget {
  const GymhiveApp({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    // Keeps push registration following the session: register after sign-in.
    ref.watch(pushRegistrationProvider);
    ref.watch(realtimeConnectionProvider);
    // Finds the session of the last run, and ends it when the API refuses it.
    ref.watch(sessionLifecycleProvider);
    final starting = ref.watch(sessionProvider.select((s) => s.starting));
    // The app shows 0-9 in both languages, but `intl` writes Arabic dates with
    // Arabic-Indic digits unless told otherwise. Set once here, so no screen
    // or picker has to remember it.
    DateFormat.useNativeDigitsByDefaultFor('ar', false);
    return MaterialApp.router(
      // The ribbon covers the top bar buttons.
      debugShowCheckedModeBanner: false,
      onGenerateTitle: (context) => AppLocalizations.of(context).appName,
      // Built here because the type scale depends on the language in use, which
      // is the device language until the user picks one.
      builder: (context, child) => Theme(
        data: buildAppTheme(Localizations.localeOf(context)),
        // Nothing of a signed-out screen shows while the stored session is looked for.
        child: starting ? const Scaffold(body: AppStateView.loading()) : child!,
      ),
      routerConfig: ref.watch(routerProvider),
      locale: ref.watch(localeProvider),
      supportedLocales: AppLocalizations.supportedLocales,
      localizationsDelegates: const [
        AppLocalizations.delegate,
        ...GlobalMaterialLocalizations.delegates,
      ],
    );
  }
}
